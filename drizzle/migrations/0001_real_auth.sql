CREATE TABLE public.profiles (
  id uuid PRIMARY KEY REFERENCES auth.users(id) ON DELETE CASCADE,
  guardian_name text NOT NULL,
  created_at timestamptz NOT NULL DEFAULT now()
);
GRANT SELECT ON public.profiles TO authenticated;
GRANT ALL ON public.profiles TO service_role;
ALTER TABLE public.profiles ENABLE ROW LEVEL SECURITY;
CREATE POLICY "Own profile read" ON public.profiles FOR SELECT TO authenticated USING (auth.uid() = id);

ALTER TABLE public.guardian_vault ADD COLUMN user_id uuid UNIQUE;
ALTER TABLE public.guardian_vault ADD COLUMN last_run_at timestamptz;
ALTER TABLE public.leaderboard ADD COLUMN user_id uuid;
COMMENT ON COLUMN public.guardian_vault.guardian_id IS 'Display name; identity is user_id';

CREATE OR REPLACE FUNCTION public.handle_new_user()
RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
DECLARE n text := 'Guardian-' || upper(substr(replace(NEW.id::text,'-',''),1,6));
BEGIN
  INSERT INTO public.profiles (id, guardian_name) VALUES (NEW.id, n);
  INSERT INTO public.guardian_vault (guardian_id, user_id, resonance_data) VALUES (n, NEW.id, 150)
  ON CONFLICT DO NOTHING;
  RETURN NEW;
END $$;
REVOKE EXECUTE ON FUNCTION public.handle_new_user() FROM PUBLIC, anon, authenticated;

CREATE TRIGGER on_auth_user_created AFTER INSERT ON auth.users
FOR EACH ROW EXECUTE FUNCTION public.handle_new_user();

GRANT SELECT ON public.guardian_vault TO authenticated;
GRANT ALL ON public.guardian_vault TO service_role;
GRANT ALL ON public.leaderboard TO service_role;
GRANT SELECT ON public.leaderboard TO anon, authenticated;
CREATE POLICY "Own vault read" ON public.guardian_vault FOR SELECT TO authenticated USING (auth.uid() = user_id);