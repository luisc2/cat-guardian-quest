import { corsHeaders } from "npm:@supabase/supabase-js@2/cors";
import { createClient } from "npm:@supabase/supabase-js@2";
import { z } from "npm:zod@3";

const Body = z.discriminatedUnion("action", [
  z.object({
    action: z.literal("submit_run"),
    guardian_id: z.string().regex(/^Guardian-[0-9A-F]{4,8}$/),
    wave: z.number().int().min(0).max(10000),
    score: z.number().int().min(0).max(100_000_000),
    sector: z.string().min(1).max(40),
    resonance_earned: z.number().int().min(0).max(100000),
  }),
  z.object({
    action: z.literal("get_vault"),
    guardian_id: z.string().regex(/^Guardian-[0-9A-F]{4,8}$/),
  }),
]);

const json = (d: unknown, status = 200) =>
  new Response(JSON.stringify(d), { status, headers: { ...corsHeaders, "Content-Type": "application/json" } });

Deno.serve(async (req) => {
  if (req.method === "OPTIONS") return new Response("ok", { headers: corsHeaders });
  try {
    const parsed = Body.safeParse(await req.json());
    if (!parsed.success) return json({ error: parsed.error.flatten().fieldErrors }, 400);
    const db = createClient(Deno.env.get("SUPABASE_URL")!, Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!);
    const b = parsed.data;

    const { data: vault } = await db.from("guardian_vault").select("*").eq("guardian_id", b.guardian_id).maybeSingle();
    if (b.action === "get_vault") return json({ vault: vault ?? { guardian_id: b.guardian_id, resonance_data: 0, best_wave: 0 } });

    const { error: e1 } = await db.from("leaderboard").insert({
      guardian_id: b.guardian_id, wave: b.wave, score: b.score, sector: b.sector,
    });
    if (e1) throw e1;
    const next = {
      guardian_id: b.guardian_id,
      resonance_data: (vault?.resonance_data ?? 0) + b.resonance_earned,
      best_wave: Math.max(vault?.best_wave ?? 0, b.wave),
      updated_at: new Date().toISOString(),
    };
    const { error: e2 } = await db.from("guardian_vault").upsert(next);
    if (e2) throw e2;
    return json({ vault: next });
  } catch (e) {
    console.error(e);
    return json({ error: String((e as Error).message ?? e) }, 500);
  }
});
