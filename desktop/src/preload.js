'use strict';
// The only door between the game page and the app. js/platform.js uses it; everything is checked again on the other side (src/main.js).
const { contextBridge, ipcRenderer } = require('electron');
const on = (ch) => (fn) => { ipcRenderer.on(ch, (e, v) => fn(v)); };
contextBridge.exposeInMainWorld('dmDesktop', {
  boot: ipcRenderer.sendSync('dm:boot'),                       // { save: { state, data }, display, hz, version }
  save: (key, value) => ipcRenderer.send('dm:save', key, value),   // value null = remove
  keepCopy: () => ipcRenderer.invoke('dm:keep-copy'),
  display: (o) => ipcRenderer.send('dm:display', o),
  busy: (on) => ipcRenderer.send('dm:busy', !!on),             // a world is being built: keep working at full speed behind other windows
  achieve: (id) => ipcRenderer.send('dm:achieve', String(id)),
  importText: (from) => ipcRenderer.invoke('dm:import', from), // 'clipboard' | 'file' -> text or null
  gpu: (name) => ipcRenderer.send('dm:gpu', String(name)),
  grab: () => ipcRenderer.send('dm:grab'),                     // the mouse for the game, without a click
  quit: () => ipcRenderer.send('dm:quit'),
  onDisplay: on('dm:display-changed'), onPause: on('dm:pause'),
});
