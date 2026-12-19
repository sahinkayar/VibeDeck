import { motion } from 'framer-motion';
import { Disc3, ExternalLink, Pause, Play } from 'lucide-react';
import { TrackCard } from '../types';

interface MusicCardProps {
  card: TrackCard;
  index: number;
  isPlaying: boolean;
  onTogglePlay: (card: TrackCard) => void;
}

export function MusicCard({ card, index, isPlaying, onTogglePlay }: MusicCardProps) {
  const fanAngle = (index - 1.5) * 1.6;

  return (
    <motion.article
      layout
      initial={{
        opacity: 0,
        y: -90,
        x: (1.5 - index) * 35,
        scale: 0.78,
        rotate: -14 + index * 5,
      }}
      animate={{
        opacity: 1,
        y: 0,
        x: 0,
        scale: 1,
        rotate: fanAngle,
      }}
      exit={{
        opacity: 0,
        y: 80,
        scale: 0.85,
        rotate: 12 - index * 4,
        transition: { duration: 0.22, ease: 'easeIn' },
      }}
      transition={{
        type: 'spring',
        stiffness: 240,
        damping: 21,
        delay: index * 0.11,
      }}
      whileHover={{
        y: -10,
        scale: 1.035,
        rotate: 0,
        transition: { type: 'spring', stiffness: 360, damping: 24 },
      }}
      className={`group relative flex h-[390px] w-full flex-col justify-between overflow-hidden rounded-3xl border bg-zinc-900 shadow-2xl transition-shadow ${
        isPlaying
          ? 'border-violet-400/80 shadow-violet-500/30 ring-2 ring-violet-400/40'
          : 'border-white/15 shadow-black/60 hover:border-white/30'
      }`}
    >
      {/* Background artwork */}
      {card.artworkUrl ? (
        <img
          src={card.artworkUrl}
          alt={`${card.artist} - ${card.title}`}
          className="absolute inset-0 h-full w-full object-cover transition-transform duration-500 group-hover:scale-105"
          loading="lazy"
        />
      ) : (
        <div className="absolute inset-0 flex items-center justify-center bg-gradient-to-br from-violet-900/60 via-zinc-900 to-fuchsia-950">
          <Disc3 className="h-20 w-20 text-white/20" />
        </div>
      )}

      {/* Readability gradient overlay */}
      <div className="absolute inset-0 bg-gradient-to-t from-black via-black/45 to-black/35" />

      {/* Top row: Vibe reason + Play button */}
      <div className="relative z-10 flex items-start justify-between gap-2 p-4">
        <span className="inline-block max-w-[75%] rounded-full border border-white/15 bg-black/55 px-3 py-1 text-xs font-medium text-zinc-100 backdrop-blur-md">
          {card.vibeReason}
        </span>

        {card.previewUrl && (
          <button
            type="button"
            onClick={() => onTogglePlay(card)}
            title={isPlaying ? 'Durdur' : '30 sn önizleme çal'}
            className={`flex h-10 w-10 shrink-0 cursor-pointer items-center justify-center rounded-full border backdrop-blur-md transition ${
              isPlaying
                ? 'border-violet-300 bg-violet-500 text-white shadow-lg shadow-violet-500/40'
                : 'border-white/20 bg-black/55 text-white hover:bg-white/20'
            }`}
          >
            {isPlaying ? <Pause className="h-4 w-4" /> : <Play className="ml-0.5 h-4 w-4" />}
          </button>
        )}
      </div>

      {/* Bottom row: Artist, Song, External link */}
      <div className="relative z-10 p-5">
        {isPlaying && (
          <div className="mb-2 flex items-center gap-1.5 text-xs font-medium text-violet-300">
            <span className="inline-block h-2 w-2 animate-pulse rounded-full bg-violet-400" />
            Önizleme çalıyor
          </div>
        )}

        <h3 className="line-clamp-2 text-xl font-bold leading-tight text-white drop-shadow">
          {card.title}
        </h3>
        <p className="mt-1 truncate text-sm font-semibold text-violet-200">
          {card.artist}
        </p>

        <div className="mt-3 flex items-center justify-between gap-2 border-t border-white/10 pt-3 text-xs text-zinc-300">
          <span className="truncate">{card.album || 'Single'}</span>
          {card.externalUrl && (
            <a
              href={card.externalUrl}
              target="_blank"
              rel="noreferrer"
              className="inline-flex shrink-0 items-center gap-1 font-medium text-white/90 hover:text-violet-300"
            >
              Dinle <ExternalLink className="h-3.5 w-3.5" />
            </a>
          )}
        </div>
      </div>
    </motion.article>
  );
}
