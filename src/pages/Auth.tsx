import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { supabase } from "@/integrations/supabase/client";
import { lovable } from "@/integrations/lovable/index";
import { toast } from "sonner";

const Auth = () => {
  const nav = useNavigate();
  const [mode, setMode] = useState<"in" | "up">("in");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    if (mode === "up") {
      const { error } = await supabase.auth.signUp({ email, password, options: { emailRedirectTo: window.location.origin } });
      if (error) toast.error(error.message);
      else toast.success("Confira seu e-mail para confirmar a conta.");
    } else {
      const { error } = await supabase.auth.signInWithPassword({ email, password });
      if (error) toast.error("E-mail ou senha incorretos.");
      else nav("/");
    }
    setBusy(false);
  };

  const google = async () => {
    const r = await lovable.auth.signInWithOAuth("google", { redirect_uri: window.location.origin });
    if (r.error) toast.error("Não foi possível entrar com Google.");
  };

  return (
    <main className="flex min-h-screen items-center justify-center bg-background bg-grid p-4 text-foreground">
      <div className="w-full max-w-sm rounded border border-primary/40 bg-card p-6 glow-primary">
        <h1 className="mb-1 font-display text-2xl font-black text-primary text-glow">CATKEEPER</h1>
        <p className="mb-6 text-sm text-muted-foreground">
          {mode === "in" ? "Entre para salvar seus Dados de Ressonância." : "Crie sua conta de Guardião (+150 ◈)."}
        </p>
        <Button variant="outline" className="mb-4 w-full" onClick={google}>Continuar com Google</Button>
        <form onSubmit={submit} className="space-y-3">
          <Input type="email" placeholder="E-mail" value={email} onChange={(e) => setEmail(e.target.value)} required />
          <Input type="password" placeholder="Senha (mín. 6)" minLength={6} value={password} onChange={(e) => setPassword(e.target.value)} required />
          <Button type="submit" className="w-full font-display" disabled={busy}>
            {mode === "in" ? "ENTRAR" : "CRIAR CONTA"}
          </Button>
        </form>
        <button className="mt-4 w-full text-sm text-accent" onClick={() => setMode(mode === "in" ? "up" : "in")}>
          {mode === "in" ? "Não tem conta? Criar agora" : "Já tem conta? Entrar"}
        </button>
        <Button variant="ghost" className="mt-2 w-full" onClick={() => nav("/")}>Jogar como Convidado</Button>
      </div>
    </main>
  );
};

export default Auth;
