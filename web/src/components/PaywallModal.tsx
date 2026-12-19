import { AnimatePresence, motion } from 'framer-motion';
import { Check, Crown, Sparkles, X } from 'lucide-react';

interface PaywallModalProps {
  open: boolean;
  onClose: () => void;
  onUpgrade: () => Promise<void>;
  upgrading: boolean;
}

export function PaywallModal({ open, onClose, onUpgrade, upgrading }: PaywallModalProps) {
  return (
    <AnimatePresence>
      {open && (
        <motion.div
          initial={{ opacity: 0 }}
          animate={{ opacity: 1 }}
          exit={{ opacity: 0 }}
          className="fixed inset-0 z-50 flex items-center justify-center bg-black/75 p-4 backdrop-blur-sm"
        >
          <motion.div
            initial={{ opacity: 0, scale: 0.92, y: 16 }}
            animate={{ opacity: 1, scale: 1, y: 0 }}
            exit={{ opacity: 0, scale: 0.94, y: 12 }}
            className="relative w-full max-w-md overflow-hidden rounded-3xl border border-violet-400/25 bg-zinc-950 p-6 shadow-2xl shadow-violet-950/50"
          >
            <button
              type="button"
              onClick={onClose}
              className="absolute right-4 top-4 cursor-pointer rounded-full p-1.5 text-zinc-400 hover:bg-white/10 hover:text-white"
            >
              <X className="h-5 w-5" />
            </button>

            <div className="mb-4 inline-flex h-12 w-12 items-center justify-center rounded-2xl bg-gradient-to-br from-violet-500 to-fuchsia-500 text-white shadow-lg shadow-violet-500/30">
              <Crown className="h-6 w-6" />
            </div>

            <h2 className="text-2xl font-bold text-white">
              Ücretsiz Reroll Hakkın Doldu
            </h2>
            <p className="mt-2 text-sm text-zinc-400">
              Free plandaki 3 ücretsiz reroll hakkını kullandın. Sınırsız kart dağıtımı ve AI keşfi için VibeDeck Pro&apos;ya geçebilirsin.
            </p>

            <div className="mt-5 space-y-2.5 rounded-2xl border border-white/10 bg-white/[0.03] p-4 text-sm text-zinc-200">
              <div className="flex items-center gap-2.5">
                <Check className="h-4 w-4 text-violet-400" />
                <span>Sınırsız Reroll &amp; yeni deste dağıtımı</span>
              </div>
              <div className="flex items-center gap-2.5">
                <Check className="h-4 w-4 text-violet-400" />
                <span>Gemini AI ile daha derin ruh hali eşleştirmesi</span>
              </div>
              <div className="flex items-center gap-2.5">
                <Check className="h-4 w-4 text-violet-400" />
                <span>Tek tıkla 30 sn önizleme ve dışa aktarım</span>
              </div>
            </div>

            <button
              type="button"
              disabled={upgrading}
              onClick={onUpgrade}
              className="mt-6 flex w-full cursor-pointer items-center justify-center gap-2 rounded-2xl bg-gradient-to-r from-violet-600 to-fuchsia-600 px-5 py-3.5 text-sm font-semibold text-white shadow-lg shadow-violet-600/30 transition hover:brightness-110 disabled:opacity-60"
            >
              <Sparkles className="h-4 w-4" />
              {upgrading ? 'Aktif ediliyor...' : "Pro'ya Geç — Sınırsız Aç (Demo)"}
            </button>
          </motion.div>
        </motion.div>
      )}
    </AnimatePresence>
  );
}
