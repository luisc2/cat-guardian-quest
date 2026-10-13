// Perfil de convidado salvo só neste navegador, até o jogador vincular uma conta.
export type GuestData = { name: string; resonance: number; bestWave: number };

const KEY = "catkeeper_guest";

export const getGuest = (): GuestData => {
  try {
    const raw = localStorage.getItem(KEY);
    if (raw) return JSON.parse(raw) as GuestData;
  } catch { /* dados corrompidos: recria */ }
  const g: GuestData = { name: `Guardian-${Math.floor(1000 + Math.random() * 9000)}`, resonance: 0, bestWave: 0 };
  localStorage.setItem(KEY, JSON.stringify(g));
  return g;
};

export const saveGuestRun = (wave: number, score: number) => {
  const g = getGuest();
  const earned = Math.floor(score / 100) + wave * 5;
  const next = { ...g, resonance: g.resonance + earned, bestWave: Math.max(g.bestWave, wave) };
  localStorage.setItem(KEY, JSON.stringify(next));
  return { guest: next, earned };
};

export const hasGuestProgress = () => localStorage.getItem(KEY) !== null;
export const clearGuest = () => localStorage.removeItem(KEY);
