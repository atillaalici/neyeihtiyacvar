import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  allowedDevOrigins: ["192.168.1.101"],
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
