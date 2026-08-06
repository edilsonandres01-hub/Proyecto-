const { app, BrowserWindow, shell } = require('electron');

const MEETING_UI = process.env.MEETING_UI_URL || 'http://localhost:3000/meeting';

function createWindow() {
  const win = new BrowserWindow({
    width: 1280,
    height: 840,
    title: 'Meeting Copilot',
    webPreferences: {
      contextIsolation: true,
      nodeIntegration: false,
    },
  });

  win.loadURL(MEETING_UI);
  win.webContents.setWindowOpenHandler(({ url }) => {
    shell.openExternal(url);
    return { action: 'deny' };
  });
}

app.whenReady().then(createWindow);
app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') app.quit();
});
app.on('activate', () => {
  if (BrowserWindow.getAllWindows().length === 0) createWindow();
});
