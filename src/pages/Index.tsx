import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { Button } from "@/components/ui/button";
import { Maximize2, RotateCw, Shield, Trophy, Gamepad2, Cpu, LogOut } from "lucide-react";
import { supabase } from "@/integrations/supabase/client";
import type { Session } from "@supabase/supabase-js";
import { toast } from "sonner";
import { getGuest, saveGuestRun, hasGuestProgress, clearGuest } from "@/lib/guest";

const GAME_URL = "/game/index.html";

type Row = { id: string; guardian_id: string; wave: number; score: number; sector: string; user_id: string | null };

const Index = () => {
  const frameRef = useRef<HTMLDivElement>(null);
  const [gameAvailable, setGameAvailable] = useState<boolean | null>(null);
  const [playing, setPlaying] = useState(false);
  const [session, setSession] = useState<Session | null>(null);
  const [guardian, setGuardian] = useState("");
  const [rows, setRows] = useState<Row[]>([]);
  const [resonance, setResonance] = useState(0);

  const loadBoard = () =>
    supabase.from("leaderboard").select("id,guardian_id,wave,score,sector,user_id").not("user_id", "is", null)
      .order("score", { ascending: false }).limit(10)
      .then(({ data }) => setRows((data as Row[]) ?? []));

  useEffect(() => {
    const { data: sub } = supabase.auth.onAuthStateChange((_e, s) => setSession(s));
    supabase.auth.getSession().then(({ data }) => setSession(data.session));
    fetch(GAME_URL, { method: "HEAD" })
      .then((r) => setGameAvailable(r.ok && (r.headers.get("content-type") ?? "").includes("html")))
      .catch(() => setGameAvailable(false));
    loadBoard();
    return () => sub.subscription.unsubscribe();
  }, []);

  const userId = session?.user.id;
  useEffect(() => {
    if (!userId) {
      const g = getGuest();
      setGuardian(g.name); setResonance(g.resonance);
    } else {
      (async () => {
        // Ao entrar pela primeira vez, leva o progresso do convidado para a conta (+150 ◈).
        if (hasGuestProgress()) {
          const g = getGuest();
          const { data } = await supabase.functions.invoke("game-api", {
            body: { action: "link_guest", resonance: g.resonance, best_wave: g.bestWave },
          });
          if (data && !data.error) {
            clearGuest();
            if (data.linked) toast.success("Conta vinculada! +150 ◈ e progresso de convidado salvos.");
          }
        }
        const { data } = await supabase.functions.invoke("game-api", { body: { action: "get_vault" } });
        setResonance(data?.vault?.resonance_data ?? 0); setGuardian(data?.guardian ?? "");
      })();
    }
    // O jogo WebGL envia o fim da partida com window.parent.postMessage({ type: "catkeeper_run", ... })
    const onMsg = async (e: MessageEvent) => {
      if (e.origin !== window.location.origin || e.data?.type !== "catkeeper_run") return;
      const wave = Math.max(1, Math.round(Number(e.data.wave) || 1));
      const score = Math.max(0, Math.round(Number(e.data.score) || 0));
      const sector = String(e.data.sector ?? "");
      if (!userId) {
        const { guest, earned } = saveGuestRun(wave, score);
        setResonance(guest.resonance);
        toast.success(`+${earned} ◈ salvos neste aparelho. Vincule uma conta para entrar no ranking (+150 ◈).`);
        return;
      }
      const { data, error } = await supabase.functions.invoke("game-api", {
        body: { action: "submit_run", wave, score, sector },
      });
      if (error || data?.error) {
        let reason = data?.error as string | undefined;
        const ctx = (error as { context?: Response } | null)?.context;
        if (!reason && ctx?.json) reason = (await ctx.json().catch(() => null))?.error;
        toast.error(`Partida não registrada${reason ? `: ${reason}` : "."}`);
        return;
      }
      setResonance(data.vault.resonance_data);
      toast.success(`+${data.earned} ◈ Dados de Ressonância`);
      loadBoard();
    };
    window.addEventListener("message", onMsg);
    return () => window.removeEventListener("message", onMsg);
  }, [userId]);

  const goFullscreen = async () => {
    const el = frameRef.current;
    if (!el) return;
    try {
      await el.requestFullscreen();
      const o = screen.orientation as ScreenOrientation & { lock?: (o: string) => Promise<void> };
      await o?.lock?.("landscape");
    } catch { /* ignorado */ }
  };

  return (
    <main className="min-h-screen bg-background bg-grid text-foreground">
      <header className="mx-auto flex max-w-6xl items-center justify-between px-4 py-5">
        <span className="font-display text-lg font-black text-primary text-glow">CATKEEPER</span>
        <span className="flex items-center gap-2 text-sm text-muted-foreground">
          <Shield className="h-4 w-4 text-primary" /> {guardian}
          {!session && <><span className="text-xs">(Convidado)</span> <Link to="/auth" className="text-primary">Vincular (+150 ◈)</Link></>}
        </span>
      </header>

      <section className="mx-auto max-w-6xl px-4 pb-8 pt-4">
        <p className="mb-2 text-sm uppercase tracking-[0.3em] text-accent">Protocolo Âncora-01</p>
        <h1 className="text-3xl font-black leading-tight md:text-5xl">
          Proteja <span className="text-primary text-glow">TAURIEL-01</span>.<br />O Vazio quer o gato.
        </h1>
        <p className="mt-4 max-w-xl text-lg text-muted-foreground">
          Shooter twin-stick cyberpunk direto no navegador. Segure a Âncora, sobreviva às ondas e acumule Dados de Ressonância.
        </p>
      </section>

      <section className="mx-auto max-w-6xl px-4">
        <div
          ref={frameRef}
          className="relative aspect-video w-full overflow-hidden rounded border border-primary/40 bg-card glow-primary"
        >
          {playing && gameAvailable ? (
            <iframe src={GAME_URL} title="CatKeeper" className="h-full w-full border-0" allow="fullscreen; autoplay; gamepad" />
          ) : (
            <div className="scanlines flex h-full flex-col items-center justify-center gap-4 p-6 text-center">
              <Gamepad2 className="h-12 w-12 text-primary" />
              {gameAvailable ? (
                <Button size="lg" onClick={() => setPlaying(true)} className="font-display">
                  INICIAR MISSÃO
                </Button>
              ) : (
                <>
                  <p className="font-display text-lg">Aguardando a build WebGL</p>
                  <p className="max-w-md text-sm text-muted-foreground">
                    Assim que a build do jogo for enviada, ela roda aqui com tela cheia e modo paisagem.
                  </p>
                </>
              )}
            </div>
          )}
        </div>
        <div className="mt-3 flex flex-wrap items-center justify-between gap-3">
          <p className="flex items-center gap-2 text-sm text-muted-foreground md:hidden">
            <RotateCw className="h-4 w-4 text-accent" /> Gire o celular para o modo paisagem
          </p>
          <Button variant="outline" size="sm" onClick={goFullscreen} className="ml-auto">
            <Maximize2 className="mr-2 h-4 w-4" /> Tela cheia
          </Button>
        </div>
      </section>

      <section className="mx-auto grid max-w-6xl gap-6 px-4 py-12 md:grid-cols-3">
        <div className="rounded border border-border bg-card p-5">
          <h2 className="mb-4 flex items-center gap-2 text-sm font-bold"><Cpu className="h-4 w-4 text-primary" /> GUARDIÃO</h2>
          <p className="text-sm text-muted-foreground">Identidade</p>
          <p className="font-display text-xl text-primary">{guardian}{!session && <span className="ml-2 text-xs text-muted-foreground">Convidado</span>}</p>
          <p className="mt-4 text-sm text-muted-foreground">Dados de Ressonância</p>
          <p className="font-display text-xl">{resonance.toLocaleString("pt-BR")} ◈</p>
          {session ? (
            <Button variant="secondary" className="mt-5 w-full" onClick={() => supabase.auth.signOut()}>
              <LogOut className="mr-2 h-4 w-4" /> Sair
            </Button>
          ) : (
            <Button asChild className="mt-5 w-full"><Link to="/auth">Vincular conta e salvar progresso (+150 ◈)</Link></Button>
          )}
        </div>

        <div className="rounded border border-border bg-card p-5 md:col-span-2">
          <h2 className="mb-4 flex items-center gap-2 text-sm font-bold"><Trophy className="h-4 w-4 text-accent" /> RANKING GLOBAL</h2>
          {rows.length === 0 && (
            <p className="text-sm text-muted-foreground">Nenhuma partida registrada ainda. Seja o primeiro Guardião no ranking.</p>
          )}
          <ol className="divide-y divide-border">
            {rows.map((r, i) => (
              <li key={r.id} className="flex items-center gap-3 py-2.5">
                <span className={`w-6 font-display text-sm ${i === 0 ? "text-accent" : "text-muted-foreground"}`}>{i + 1}</span>
                <span className={`flex-1 font-semibold ${r.user_id === userId ? "text-primary" : ""}`}>{r.guardian_id}</span>
                <span className="hidden text-sm text-muted-foreground sm:block">{r.sector}</span>
                <span className="w-16 text-right text-sm">Onda {r.wave}</span>
                <span className="w-20 text-right font-display text-sm text-primary">{r.score.toLocaleString("pt-BR")}</span>
              </li>
            ))}
          </ol>
        </div>
      </section>

      <footer className="border-t border-border py-6 text-center text-xs text-muted-foreground">
        CatKeeper · Setores 01–04 · Ondas infinitas
      </footer>
    </main>
  );
};

export default Index;
