// The hit moments' sounds: recordings the mod plays too (MomentSound.cs), made by tools/moment-sounds. Each has its build-up and the
// hit where moments.json says.
import type { MomentId } from './hitMoments';

const FILES = import.meta.glob<string>('../assets/moments/*.wav', { eager: true, query: '?url', import: 'default' });
const recordings = new Map<MomentId, Promise<AudioBuffer>>();
let ctx: AudioContext | null = null;
let playing: AudioBufferSourceNode | null = null;
let wanted = 0; // counts plays and stops: a recording that arrives late stays silent

export function stopMomentSound() {
  wanted++;
  playing?.stop();
  playing = null;
}

/** speed 2 = twice as fast (and higher), as the game plays it. since = when the picture began (performance.now()). */
export async function playMomentSound(id: MomentId, volume: number, speed: number, since: number) {
  stopMomentSound();
  const mine = wanted, ac = (ctx ??= new AudioContext());
  void ac.resume();
  let recording = recordings.get(id);
  if (!recording) {
    recording = fetch(FILES[`../assets/moments/${id}.wav`]).then((r) => r.arrayBuffer()).then((b) => ac.decodeAudioData(b));
    recordings.set(id, recording);
    recording.catch(() => recordings.delete(id)); // tried again next time
  }
  const buffer = await recording;
  if (mine !== wanted) return;
  const gain = ac.createGain();
  gain.gain.value = volume;
  gain.connect(ac.destination);
  playing = ac.createBufferSource();
  playing.buffer = buffer;
  playing.playbackRate.value = speed;
  playing.connect(gain);
  playing.start(0, ((performance.now() - since) / 1000) * speed); // the first time it loads while the picture already runs
}
