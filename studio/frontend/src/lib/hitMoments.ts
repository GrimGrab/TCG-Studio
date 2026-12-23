// Hit moments: the reveal of a big pull. What it looks like is drawn by the mod's own code (Runtime/HitMoments/Drawing), which the Hit
// moments page runs too (momentStage.ts).

import data from '../assets/moments/moments.json';

/** A card's price picks its tier; one of the effects chosen for the tier plays. The mod's settings for it: from which price, which effects. */
export const TIERS = [
  { name: 'Good hit', price: 'HitPriceGood', effects: 'HitEffectsGood' },
  { name: 'Big hit', price: 'HitPriceBig', effects: 'HitEffectsBig' },
  { name: 'Jackpot', price: 'HitPriceJackpot', effects: 'HitEffectsJackpot' },
];

/**
 * What there is to know about each moment, in one place for this page, the mod (MomentInfo.cs) and the sound maker (tools/moment-sounds):
 * id = its recording; kind = its name in the mod's settings; hit = seconds of build-up before the card
 * shows; main, light = its colours; beats = what picture and sound do together on the way (heartbeats, bolts, cracks, cuts, rockets, the clock
 * stopping, the vault's locks, blows, stars, steps up, orbs); quiet = when it goes silent; still = no shaking before the hit.
 */
export type MomentId = 'gold' | 'meteor' | 'storm' | 'prism' | 'freeze' | 'phoenix' | 'shadow' | 'nova'
  | 'portal' | 'tide' | 'clock' | 'blossom' | 'decrypt' | 'blades' | 'summon' | 'fireworks' | 'dragon' | 'reels'
  | 'vault' | 'smith' | 'stars' | 'climb' | 'mana';
export interface MomentInfo { id: MomentId; kind: string; name: string; about: string; hit: number; length: number; main: string; light: string; beats?: number[]; quiet?: number; still?: boolean }
export const MOMENTS = data as MomentInfo[];
export const momentInfo = (id: MomentId) => MOMENTS.find((m) => m.id === id)!;
