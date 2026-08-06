from __future__ import annotations

from apscheduler.schedulers.background import BackgroundScheduler
from apscheduler.triggers.cron import CronTrigger

from backup_monitor.config import load_settings
from backup_monitor.runner import run_daily_check

_scheduler: BackgroundScheduler | None = None


def get_scheduler() -> BackgroundScheduler:
    global _scheduler
    if _scheduler is None:
        _scheduler = BackgroundScheduler()
    return _scheduler


def scheduled_job() -> None:
    run_daily_check()


def start_scheduler() -> BackgroundScheduler:
    settings = load_settings()
    hour = int(settings.get("schedule_hour", 7))
    minute = int(settings.get("schedule_minute", 0))
    tz = settings.get("timezone") or "America/Bogota"

    sched = get_scheduler()
    if sched.running:
        sched.remove_all_jobs()
    else:
        sched.start()

    sched.add_job(
        scheduled_job,
        CronTrigger(hour=hour, minute=minute, timezone=tz),
        id="daily_backup_check",
        replace_existing=True,
        coalesce=True,
        max_instances=1,
    )
    return sched


def reschedule_from_settings() -> str:
    settings = load_settings()
    hour = int(settings.get("schedule_hour", 7))
    minute = int(settings.get("schedule_minute", 0))
    tz = settings.get("timezone") or "America/Bogota"
    sched = get_scheduler()
    if not sched.running:
        start_scheduler()
    else:
        sched.add_job(
            scheduled_job,
            CronTrigger(hour=hour, minute=minute, timezone=tz),
            id="daily_backup_check",
            replace_existing=True,
            coalesce=True,
            max_instances=1,
        )
    return f"Programado diario {hour:02d}:{minute:02d} ({tz})"
