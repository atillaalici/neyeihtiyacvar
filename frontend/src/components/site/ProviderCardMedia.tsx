"use client";

import { BadgeCheck } from "lucide-react";
import { useMemo, useState } from "react";

import { apiBaseUrl } from "@/lib/api";

type Props = {
  providerId: string;
  providerSlug: string;
  businessName: string;
  verified?: boolean;
};

export function ProviderCardMedia({
  providerId,
  providerSlug,
  businessName,
  verified = false,
}: Props) {
  const [imageFailed, setImageFailed] = useState(false);

  const imageUrl = useMemo(
    () => `${apiBaseUrl}/api/providers/${providerId}/image`,
    [providerId],
  );

  return (
    <>
      <div className="relative h-36 w-full overflow-hidden border-b border-border bg-gradient-to-br from-orange-50 via-amber-50/70 to-white sm:h-40">
        {!imageFailed ? (
          <img
            src={imageUrl}
            alt={`${businessName} işletme görseli`}
            className="h-full w-full object-cover"
            onError={() => setImageFailed(true)}
          />
        ) : null}

        {verified ? (
          <span className="absolute left-3 top-3 inline-flex items-center gap-1 rounded-full border border-green-200 bg-white/95 px-2.5 py-1 text-[11px] font-semibold text-green-700 shadow-sm">
            <BadgeCheck className="h-3.5 w-3.5" aria-hidden="true" />
            Doğrulanmış İşletme
          </span>
        ) : null}
      </div>


    </>
  );
}