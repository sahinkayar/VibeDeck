import { FormEvent, useEffect, useRef, useState } from "react";
import { AnimatePresence, motion } from "framer-motion";
import { Crown, RefreshCw, RotateCcw, Search, Sparkles } from "lucide-react";
import {
  discoverTracks,
  fetchQuota,
  rerollTracks,
  resetQuota,
  upgradeToPro,
} from "./api";
import { MusicCard } from "./components/MusicCard";
import { PaywallModal } from "./components/PaywallModal";
import { QuotaStatus, RerollLimitError, TrackCard } from "./types";

const QUICK_PROMPTS = [
  "Gece arabada giderken dinlemelik melankolik synthwave",
  "Sporda gaza getirecek sert rap ve rock",
  "Yağmurlu günde kahve içerken sakin indie",
  "Arkadaşlarla yol gezisi için enerjik Türkçe pop/rock",
];

export default function App() {
  const [prompt, setPrompt] = useState("");
  const [activePrompt, setActivePrompt] = useState("");
  const [cards, setCards] = useState<TrackCard[]>([]);
  const [deckKey, setDeckKey] = useState(0);
  const [loading, setLoading] = useState(false);
  const [rerolling, setRerolling] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [quota, setQuota] = useState<QuotaStatus>({
    remainingRerolls: 3,
    maxFreeRerolls: 3,
    isPro: false,
  });
  const [paywallOpen, setPaywallOpen] = useState(false);
  const [upgrading, setUpgrading] = useState(false);

  const [playingTrackId, setPlayingTrackId] = useState<string | null>(null);
  const audioRef = useRef<HTMLAudioElement | null>(null);
  const LOADING_STEPS = [
    "Sunucu ve AI hazırlanıyor...",
    "Vibe analiz ediliyor...",
    "Şarkılar seçiliyor...",
    "Kapaklar ve 30 sn önizlemeler getiriliyor...",
  ];
  const [loadingStep, setLoadingStep] = useState(0);
  useEffect(() => {
    fetchQuota()
      .then(setQuota)
      .catch(() => {
        /* ignore initial quota error if backend isn't running yet */
      });

    return () => {
      audioRef.current?.pause();
    };
  }, []);
  useEffect(() => {
    if (!loading && !rerolling) {
      setLoadingStep(0);
      return;
    }

    const interval = setInterval(() => {
      setLoadingStep((prev) =>
        prev < LOADING_STEPS.length - 1 ? prev + 1 : prev,
      );
    }, 2500);

    return () => clearInterval(interval);
  }, [loading, rerolling]);
  const stopAudio = () => {
    if (audioRef.current) {
      audioRef.current.pause();
      audioRef.current = null;
    }
    setPlayingTrackId(null);
  };

  const handleTogglePlay = (card: TrackCard) => {
    if (!card.previewUrl) return;

    if (playingTrackId === card.id) {
      stopAudio();
      return;
    }

    stopAudio();
    const audio = new Audio(card.previewUrl);
    audio.volume = 0.7;
    audio.onended = () => setPlayingTrackId(null);
    audio.play().catch(() => setPlayingTrackId(null));
    audioRef.current = audio;
    setPlayingTrackId(card.id);
  };

  const runSearch = async (targetPrompt: string) => {
    const clean = targetPrompt.trim();
    if (!clean) return;

    stopAudio();
    setError(null);
    setLoading(true);
    setActivePrompt(clean);

    try {
      const data = await discoverTracks(clean);
      setCards(data.cards);
      setDeckKey((k) => k + 1);
      setQuota({
        remainingRerolls: data.remainingRerolls,
        maxFreeRerolls: data.maxFreeRerolls,
        isPro: data.isPro,
      });
    } catch (err) {
      setError(err instanceof Error ? err.message : "Şarkılar getirilemedi.");
    } finally {
      setLoading(false);
    }
  };

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    runSearch(prompt);
  };

  const handleReroll = async () => {
    if (!activePrompt) return;

    if (!quota.isPro && quota.remainingRerolls <= 0) {
      setPaywallOpen(true);
      return;
    }

    stopAudio();
    setError(null);
    setRerolling(true);

    try {
      const exclude = cards.map((c) => `${c.artist} - ${c.title}`);
      const data = await rerollTracks(activePrompt, exclude);
      setCards(data.cards);
      setDeckKey((k) => k + 1);
      setQuota({
        remainingRerolls: data.remainingRerolls,
        maxFreeRerolls: data.maxFreeRerolls,
        isPro: data.isPro,
      });
    } catch (err) {
      if (err instanceof RerollLimitError) {
        setQuota(err.quota);
        setPaywallOpen(true);
      } else {
        setError(err instanceof Error ? err.message : "Reroll başarısız oldu.");
      }
    } finally {
      setRerolling(false);
    }
  };

  const handleUpgrade = async () => {
    setUpgrading(true);
    try {
      const nextQuota = await upgradeToPro();
      setQuota(nextQuota);
      setPaywallOpen(false);
    } finally {
      setUpgrading(false);
    }
  };

  const handleResetDemo = async () => {
    const nextQuota = await resetQuota();
    setQuota(nextQuota);
  };

  return (
    <div className="mx-auto flex min-h-screen max-w-6xl flex-col px-4 py-8 sm:px-6">
      {/* Top Bar */}
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-center gap-2.5">
          <div className="flex h-10 w-10 items-center justify-center rounded-2xl bg-gradient-to-br from-violet-500 to-fuchsia-600 shadow-lg shadow-violet-500/25">
            <Sparkles className="h-5 w-5 text-white" />
          </div>
          <div>
            <h1 className="text-lg font-bold tracking-tight text-white">
              VibeDeck
            </h1>
            <p className="text-xs text-zinc-400">AI Müzik Kartları</p>
          </div>
        </div>

        <div className="flex items-center gap-2.5">
          {quota.isPro ? (
            <span className="inline-flex items-center gap-1.5 rounded-full border border-amber-400/30 bg-amber-500/15 px-3.5 py-1.5 text-xs font-semibold text-amber-300">
              <Crown className="h-3.5 w-3.5" /> PRO • Sınırsız Reroll
            </span>
          ) : (
            <span className="inline-flex items-center gap-1.5 rounded-full border border-white/15 bg-white/5 px-3.5 py-1.5 text-xs font-medium text-zinc-200">
              Ücretsiz Reroll:{" "}
              <strong className="text-violet-300">
                {quota.remainingRerolls}/{quota.maxFreeRerolls}
              </strong>
            </span>
          )}

          <button
            type="button"
            onClick={handleResetDemo}
            title="Demo hakkını sıfırla"
            className="cursor-pointer rounded-full border border-white/10 bg-white/5 p-2 text-zinc-400 transition hover:bg-white/10 hover:text-white"
          >
            <RotateCcw className="h-3.5 w-3.5" />
          </button>
        </div>
      </header>

      {/* Hero & Prompt Bar */}
      <section className="mx-auto mt-10 w-full max-w-2xl text-center">
        <h2 className="text-3xl font-extrabold tracking-tight text-white sm:text-4xl">
          Modunu yaz, AI kartları dağıtsın.
        </h2>
        <p className="mt-2.5 text-sm text-zinc-400">
          Ruh haline göre 4 şarkı kartı çek, 30 saniye dinle, beğenmezsen reroll
          at.
        </p>

        <form onSubmit={handleSubmit} className="mt-6">
          <div className="flex items-center gap-2 rounded-2xl border border-white/15 bg-zinc-900/90 p-2 shadow-xl shadow-black/40 focus-within:border-violet-400/60">
            <Search className="ml-2.5 h-5 w-5 shrink-0 text-zinc-400" />
            <input
              type="text"
              value={prompt}
              onChange={(e) => setPrompt(e.target.value)}
              placeholder="Örn: gece yağmurda araba sürerken dinlemelik synthwave..."
              className="w-full bg-transparent px-2 py-2 text-sm text-white placeholder-zinc-500 outline-none"
            />
            <button
              type="submit"
              disabled={loading || !prompt.trim()}
              className="shrink-0 cursor-pointer rounded-xl bg-gradient-to-r from-violet-600 to-fuchsia-600 px-5 py-2.5 text-sm font-semibold text-white transition hover:brightness-110 disabled:cursor-not-allowed disabled:opacity-50"
            >
              {loading ? "Dağıtılıyor..." : "Kart Dağıt"}
            </button>
          </div>
        </form>

        {/* Quick prompts */}
        <div className="mt-3.5 flex flex-wrap justify-center gap-2">
          {QUICK_PROMPTS.map((item) => (
            <button
              key={item}
              type="button"
              onClick={() => {
                setPrompt(item);
                runSearch(item);
              }}
              className="cursor-pointer rounded-full border border-white/10 bg-white/[0.04] px-3 py-1 text-xs text-zinc-300 transition hover:border-violet-400/40 hover:bg-violet-500/15 hover:text-white"
            >
              {item}
            </button>
          ))}
        </div>

        {error && (
          <p className="mt-4 rounded-xl border border-red-500/30 bg-red-500/10 px-4 py-2 text-sm text-red-300">
            {error}
          </p>
        )}
      </section>

      <main className="mt-10 flex flex-1 flex-col items-center justify-center">
        <AnimatePresence mode="wait">
          {loading || rerolling ? (
            <motion.div
              key="loading"
              initial={{ opacity: 0 }}
              animate={{ opacity: 1 }}
              exit={{ opacity: 0 }}
              className="w-full"
            >
              <p className="mb-5 text-center text-sm font-medium text-violet-300 animate-pulse">
                {LOADING_STEPS[loadingStep]}
              </p>
              <div className="grid w-full grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-4">
                {[0, 1, 2, 3].map((i) => (
                  <div
                    key={i}
                    className="h-[340px] w-full animate-pulse rounded-3xl border border-white/10 bg-zinc-900/70 p-4"
                  >
                    <div className="h-44 w-full rounded-2xl bg-white/10" />
                    <div className="mt-4 h-4 w-3/4 rounded bg-white/10" />
                    <div className="mt-2 h-3 w-1/2 rounded bg-white/5" />
                    <div className="mt-6 h-10 w-full rounded-xl bg-white/10" />
                  </div>
                ))}
              </div>
            </motion.div>
          ) : cards.length > 0 ? (
            <motion.div
              key={deckKey}
              className="grid w-full grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-4"
            >
              {cards.map((card, index) => (
                <MusicCard
                  key={card.id}
                  card={card}
                  index={index}
                  isPlaying={playingTrackId === card.id}
                  onTogglePlay={handleTogglePlay}
                />
              ))}
            </motion.div>
          ) : (
            <motion.div
              key="empty"
              initial={{ opacity: 0 }}
              animate={{ opacity: 1 }}
              className="rounded-3xl border border-dashed border-white/10 bg-white/[0.02] px-8 py-14 text-center text-sm text-zinc-500"
            >
              Yukarıya bir vibe yaz veya hazır etiketlerden birine tıkla,
              kartların masaya dağılsın.
            </motion.div>
          )}
        </AnimatePresence>

        {/* Reroll Bar */}
        {cards.length > 0 && !loading && (
          <div className="mt-10 flex flex-col items-center gap-2">
            <button
              type="button"
              onClick={handleReroll}
              disabled={rerolling || loading}
              className="inline-flex cursor-pointer items-center gap-2.5 rounded-2xl border border-white/15 bg-zinc-900 px-6 py-3.5 text-sm font-semibold text-white shadow-lg transition hover:border-violet-400/50 hover:bg-zinc-800 disabled:opacity-50"
            >
              <RefreshCw
                className={`h-4 w-4 ${rerolling ? "animate-spin" : ""}`}
              />
              {rerolling
                ? "Yeni kartlar taranıyor..."
                : "Beğenmedim, Reroll At"}
              {!quota.isPro && (
                <span className="rounded-full bg-violet-500/20 px-2.5 py-0.5 text-xs text-violet-300">
                  {quota.remainingRerolls}/{quota.maxFreeRerolls}
                </span>
              )}
            </button>
          </div>
        )}
      </main>

      <PaywallModal
        open={paywallOpen}
        onClose={() => setPaywallOpen(false)}
        onUpgrade={handleUpgrade}
        upgrading={upgrading}
      />
    </div>
  );
}
