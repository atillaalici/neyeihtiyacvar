import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  output: "standalone",
  allowedDevOrigins: ["192.168.1.101"],
  async headers() {
    return [
      {
        source: "/guvenli-giris",
        headers: [
          {
            key: "Cache-Control",
            value: "no-store, max-age=0",
          },
          {
            key: "Referrer-Policy",
            value: "no-referrer",
          },
          {
            key: "X-Robots-Tag",
            value: "noindex, nofollow",
          },
          {
            key: "X-Frame-Options",
            value: "DENY",
          },
        ],
      },
    ];
  },
  async redirects() {
    return [{
      source: "/:path*",
      has: [{ type: "host" as const, value: "www.neyeihtiyacvar.com" }],
      destination: "https://neyeihtiyacvar.com/:path*",
      permanent: true,
    }];
  },
};

export default nextConfig;
