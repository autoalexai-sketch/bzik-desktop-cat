// The voice of Bzik the cat. No recordings: this code computes both sounds (Web Audio API).
// To repeat: open a browser console, paste the whole file, then await bzikSound('meow').
// It returns the samples, mono, 22050 Hz. art/meow.wav and art/purr.wav hold the same samples,
// scaled to a peak of 13000 and stored as 16-bit PCM.
async function bzikSound(kind) {
  const ac = new OfflineAudioContext(1, 22050 * (kind === 'meow' ? 0.75 : 2.05), 22050);
  const t = 0.02, g = ac.createGain(), o = ac.createOscillator(), f = ac.createBiquadFilter();
  o.type = 'sawtooth'; f.type = 'bandpass';
  o.connect(f); f.connect(g); g.connect(ac.destination);
  g.gain.setValueAtTime(0, t);
  if (kind === 'meow') {
    f.Q.value = 2.2;
    o.frequency.setValueAtTime(420, t); o.frequency.linearRampToValueAtTime(720, t + 0.16); o.frequency.linearRampToValueAtTime(390, t + 0.62);
    f.frequency.setValueAtTime(700, t); f.frequency.linearRampToValueAtTime(2100, t + 0.2); f.frequency.linearRampToValueAtTime(600, t + 0.62);
    g.gain.linearRampToValueAtTime(0.34, t + 0.08); g.gain.linearRampToValueAtTime(0, t + 0.66);
    o.start(t); o.stop(t + 0.7);
  } else {
    o.frequency.value = 52; f.type = 'lowpass'; f.frequency.value = 420;
    const l = ac.createOscillator(), lg = ac.createGain();
    l.frequency.value = 23; lg.gain.value = 0.16; l.connect(lg); lg.connect(g.gain);
    g.gain.linearRampToValueAtTime(0.2, t + 0.3); g.gain.setValueAtTime(0.2, t + 1.6); g.gain.linearRampToValueAtTime(0, t + 2);
    o.start(t); l.start(t); o.stop(t + 2); l.stop(t + 2);
  }
  return Array.from((await ac.startRendering()).getChannelData(0));
}
