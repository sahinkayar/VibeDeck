export interface TrackCard {
  id: string;
  title: string;
  artist: string;
  album: string;
  artworkUrl: string;
  previewUrl: string | null;
  externalUrl: string | null;
  vibeReason: string;
  durationMs: number | null;
}

export interface QuotaStatus {
  remainingRerolls: number;
  maxFreeRerolls: number;
  isPro: boolean;
}

export interface DiscoverResponse extends QuotaStatus {
  cards: TrackCard[];
  usedFallback: boolean;
  fallbackReason?: string | null;
}

export class RerollLimitError extends Error {
  quota: QuotaStatus;

  constructor(message: string, quota: QuotaStatus) {
    super(message);
    this.name = 'RerollLimitError';
    this.quota = quota;
  }
}
