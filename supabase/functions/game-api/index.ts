import { corsHeaders } from "npm:@supabase/supabase-js@2/cors";
import { createClient } from "npm:@supabase/supabase-js@2";
import { z } from "npm:zod@3";

const SECTORS = ["Laboratório", "Reator de Fusão", "Data Cathedral", "Orbital Graveyard"] as const;

// O jogo pode mandar "SETOR 01 // LABORATÓRIO ABANDONADO", "Laboratório Abandonado" etc.
const normalizeSector = (raw: unknown): (typeof SECTORS)[number] => {
  const s = String(raw ?? "").toLowerCase();
  if (/reator|fus|reactor|\b0?2\b/.test(s)) return "Reator de Fusão";
  if (/catedral|cathedral|\b0?3\b/.test(s)) return "Data Cathedral";
  if (/orbital|graveyard|cemit|\b0?4\b/.test(s)) return "Orbital Graveyard";
  return "Laboratório";
};

// Aceita números vindos como texto/decimal do WebGL e arredonda.
const intIn = (min: number, max: number) =>
  z.coerce.number().finite().transform((n) => Math.round(n)).pipe(z.number().int().min(min).max(max));

const Body = z.discriminatedUnion("action", [
  z.object({
    action: z.literal("submit_run"),
    wave: z.coerce.number().finite().transform((n) => Math.max(1, Math.round(n))).pipe(z.number().max(500)),
    score: intIn(0, 10_000_000),
    sector: z.unknown().transform(normalizeSector),
  }),
  z.object({ action: z.literal("get_vault") }),
  z.object({
    action: z.literal("link_guest"),
    resonance: z.number().int().min(0).max(1_000_000),
    best_wave: z.number().int().min(0).max(500),
  }),
]);

// Bônus por vincular a conta e teto do progresso local importado (não verificável no servidor).
const LINK_BONUS = 150;
const MAX_GUEST_IMPORT = 2000;

// Regras anti-fraude: pontuação máxima plausível por onda e intervalo mínimo entre partidas.
const MAX_SCORE_PER_WAVE = 2500;
const MIN_SECONDS_BETWEEN_RUNS = 30;
const MIN_SECONDS_PER_WAVE = 8;

const json = (d: unknown, status = 200) =>
  new Response(JSON.stringify(d), { status, headers: { ...corsHeaders, "Content-Type": "application/json" } });

Deno.serve(async (req) => {
  if (req.method === "OPTIONS") return new Response("ok", { headers: corsHeaders });
  try {
    const url = Deno.env.get("SUPABASE_URL")!;
    const token = (req.headers.get("Authorization") ?? "").replace(/^Bearer\s+/i, "");
    const db = createClient(url, Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!);

    const parsed = Body.safeParse(await req.json().catch(() => ({})));
    if (!parsed.success) return json({ error: "Dados inválidos" }, 400);
    const b = parsed.data;

    const { data: claims } = token ? await db.auth.getClaims(token) : { data: null };
    const userId = claims?.claims?.sub as string | undefined;
    if (!userId) {
      if (b.action === "get_vault") return json({ vault: null, guardian: null });
      return json({ error: "Faça login para jogar valendo." }, 401);
    }
    const user = { id: userId };

    const { data: profile } = await db.from("profiles").select("guardian_name").eq("id", user.id).maybeSingle();
    const name = profile?.guardian_name ?? "Guardian-" + user.id.replace(/-/g, "").slice(0, 6).toUpperCase();
    const { data: vault } = await db.from("guardian_vault").select("*").eq("user_id", user.id).maybeSingle();
    const cur = vault ?? { guardian_id: name, user_id: user.id, resonance_data: 0, best_wave: 0, last_run_at: null };

    if (b.action === "get_vault") return json({ vault: cur, guardian: name });

    if (b.action === "link_guest") {
      // Só uma vez: contas que já têm cofre não recebem o bônus de novo.
      if (vault) return json({ vault: cur, guardian: name, linked: false });
      const linked = {
        guardian_id: name,
        user_id: user.id,
        resonance_data: LINK_BONUS + Math.min(b.resonance, MAX_GUEST_IMPORT),
        best_wave: b.best_wave,
        last_run_at: null,
        updated_at: new Date().toISOString(),
      };
      const { error } = await db.from("guardian_vault").insert(linked);
      if (error) throw error;
      return json({ vault: linked, guardian: name, linked: true });
    }

    const now = Date.now();
    const last = cur.last_run_at ? new Date(cur.last_run_at).getTime() : 0;
    const since = (now - last) / 1000;
    if (since < MIN_SECONDS_BETWEEN_RUNS) return json({ error: "Partida enviada rápido demais." }, 429);
    if (last && since < b.wave * MIN_SECONDS_PER_WAVE) return json({ error: "Partida impossível de ser tão curta." }, 422);
    if (b.score > b.wave * MAX_SCORE_PER_WAVE) return json({ error: "Pontuação incompatível com a onda." }, 422);

    // Recompensa calculada no servidor — o jogo não decide quanto ganha.
    const earned = Math.floor(b.score / 100) + b.wave * 5;

    const { error: e1 } = await db.from("leaderboard").insert({
      guardian_id: name, user_id: user.id, wave: b.wave, score: b.score, sector: b.sector,
    });
    if (e1) throw e1;
    const next = {
      guardian_id: name,
      user_id: user.id,
      resonance_data: cur.resonance_data + earned,
      best_wave: Math.max(cur.best_wave, b.wave),
      last_run_at: new Date(now).toISOString(),
      updated_at: new Date(now).toISOString(),
    };
    const { error: e2 } = await db.from("guardian_vault").upsert(next, { onConflict: "user_id" });
    if (e2) throw e2;
    return json({ vault: next, earned, guardian: name });
  } catch (e) {
    console.error(e);
    return json({ error: "Erro interno" }, 500);
  }
});
