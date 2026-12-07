import { adventurerNeutral, createAvatar } from '../../lib/dicebear/dicebear.min.js';

// A user's avatar (A60): DiceBear's Adventurer Neutral drawn here from the seed they picked, or from
// their id until they pick one. A data: URI in an <img> (the CSP's img-src takes data:).
export const avatarUrl = (seed) => createAvatar(adventurerNeutral, { seed: seed ?? '' }).toDataUri();

export const seedOf = (user) => user?.avatarSeed || user?.id || '';

// A new face: 12 random letters and digits (the API takes [A-Za-z0-9_-], up to 50).
export const newSeed = () => crypto.randomUUID().replaceAll('-', '').slice(0, 12);

// Every [data-member-avatar] image (the sidebar's user menu) takes the user's face.
export function drawAvatars(user) {
  const url = avatarUrl(seedOf(user));
  for (const img of document.querySelectorAll('[data-member-avatar]')) img.src = url;
}
