using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Meeting.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Meeting.Infrastructure.Media;

/// <summary>FFmpeg-backed normalizer; passthrough if ffmpeg missing.</summary>
public sealed class FfmpegAudioNormalizer(ILogger<FfmpegAudioNormalizer> log) : IAudioNormalizer
{
    public async Task<Stream> NormalizeAsync(Stream input, CancellationToken ct = default)
    {
        var ffmpeg = Environment.GetEnvironmentVariable("FFMPEG_PATH") ?? "ffmpeg";
        var tmpIn = Path.Combine(Path.GetTempPath(), $"meet-in-{Guid.NewGuid():N}.webm");
        var tmpOut = Path.Combine(Path.GetTempPath(), $"meet-out-{Guid.NewGuid():N}.wav");
        await using (var fs = File.Create(tmpIn))
        {
            await input.CopyToAsync(fs, ct);
        }

        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = ffmpeg,
                Arguments = $"-y -i \"{tmpIn}\" -ac 1 -ar 16000 -f wav \"{tmpOut}\"",
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false
            };
            using var proc = System.Diagnostics.Process.Start(psi);
            if (proc is null)
            {
                log.LogWarning("ffmpeg not started — passthrough");
                return File.OpenRead(tmpIn);
            }

            await proc.WaitForExitAsync(ct);
            if (proc.ExitCode != 0 || !File.Exists(tmpOut))
            {
                log.LogWarning("ffmpeg failed ({Code}) — passthrough", proc.ExitCode);
                return File.OpenRead(tmpIn);
            }

            return File.OpenRead(tmpOut);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "ffmpeg unavailable — passthrough");
            return File.OpenRead(tmpIn);
        }
    }
}

public sealed class DeepgramSpeechToText(
    IHttpClientFactory httpClientFactory,
    ILogger<DeepgramSpeechToText> log) : ISpeechToTextService
{
    public async Task<IReadOnlyList<TranscriptChunk>> TranscribeAsync(Stream audio, string locale, CancellationToken ct = default)
    {
        var key = Environment.GetEnvironmentVariable("DEEPGRAM_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
        {
            log.LogWarning("DEEPGRAM_API_KEY missing — Whisper/local fallback stub");
            return await new WhisperBatchSpeechToText(log).TranscribeAsync(audio, locale, ct);
        }

        var client = httpClientFactory.CreateClient("deepgram");
        using var content = new StreamContent(audio);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
        var lang = locale.StartsWith("es", StringComparison.OrdinalIgnoreCase) ? "es" : "en";
        var url = $"https://api.deepgram.com/v1/listen?model=nova-2&smart_format=true&diarize=true&language={lang}";
        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
        req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Token", key);
        var res = await client.SendAsync(req, ct);
        var json = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
        {
            log.LogError("Deepgram error {Status}: {Body}", res.StatusCode, json);
            return [new TranscriptChunk($"[deepgram-error] {res.StatusCode}", true, null, null)];
        }

        using var doc = JsonDocument.Parse(json);
        var chunks = new List<TranscriptChunk>();
        if (doc.RootElement.TryGetProperty("results", out var results)
            && results.TryGetProperty("channels", out var channels)
            && channels.GetArrayLength() > 0)
        {
            var alts = channels[0].GetProperty("alternatives");
            if (alts.GetArrayLength() > 0)
            {
                var transcript = alts[0].GetProperty("transcript").GetString() ?? "";
                chunks.Add(new TranscriptChunk(transcript, true, null, null));
            }
        }

        return chunks.Count == 0 ? [new TranscriptChunk("", true, null, null)] : chunks;
    }

    public async IAsyncEnumerable<TranscriptChunk> StreamAsync(
        Stream audio,
        string locale,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        // For v1 we batch-normalize then emit finals; websocket streaming can replace this.
        var batch = await TranscribeAsync(audio, locale, ct);
        foreach (var c in batch) yield return c;
    }
}

public sealed class WhisperBatchSpeechToText(ILogger logger) : ISpeechToTextService
{
    public Task<IReadOnlyList<TranscriptChunk>> TranscribeAsync(Stream audio, string locale, CancellationToken ct = default)
    {
        // Offline stub: when OPENAI_API_KEY + whisper binary available, shell out; else empty marker.
        var key = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
        {
            logger.LogWarning("Whisper fallback: no OPENAI_API_KEY — returning empty chunk");
            IReadOnlyList<TranscriptChunk> empty = [new TranscriptChunk("", true, "system", 0)];
            return Task.FromResult(empty);
        }

        IReadOnlyList<TranscriptChunk> placeholder =
        [
            new TranscriptChunk("[whisper-batch pending upload]", true, null, 0.5)
        ];
        return Task.FromResult(placeholder);
    }

    public async IAsyncEnumerable<TranscriptChunk> StreamAsync(
        Stream audio,
        string locale,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        foreach (var c in await TranscribeAsync(audio, locale, ct)) yield return c;
    }
}
