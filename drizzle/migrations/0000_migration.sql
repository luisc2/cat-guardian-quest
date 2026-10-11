CREATE TABLE public.leaderboard (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  guardian_id text NOT NULL,
  wave integer NOT NULL DEFAULT 0,
  score integer NOT NULL DEFAULT 0,
  sector text NOT NULL DEFAULT 'Laboratório',
  created_at timestamptz NOT NULL DEFAULT now()
);
GRANT SELECT ON public.leaderboard TO anon, authenticated;
GRANT ALL ON public.leaderboard TO service_role;
ALTER TABLE public.leaderboard ENABLE ROW LEVEL SECURITY;
CREATE POLICY "Ranking público" ON public.leaderboard FOR SELECT USING (true);
CREATE INDEX leaderboard_score_idx ON public.leaderboard (score DESC);

CREATE TABLE public.guardian_vault (
  guardian_id text PRIMARY KEY,
  resonance_data integer NOT NULL DEFAULT 0,
  best_wave integer NOT NULL DEFAULT 0,
  updated_at timestamptz NOT NULL DEFAULT now()
);
GRANT ALL ON public.guardian_vault TO service_role;
ALTER TABLE public.guardian_vault ENABLE ROW LEVEL SECURITY;