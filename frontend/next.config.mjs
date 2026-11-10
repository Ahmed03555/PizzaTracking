/** @type {import('next').NextConfig} */

// Static assets (JS/CSS chunks, fonts) are served from the CDN when NEXT_PUBLIC_CDN_URL is set.
const cdnUrl = process.env.NEXT_PUBLIC_CDN_URL || undefined;
const apiUrl = new URL(process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5229');

const remote = (url) => ({
  protocol: url.protocol.replace(':', ''),
  hostname: url.hostname,
  port: url.port,
  pathname: '/images/**',
});

const nextConfig = {
  // Self-contained server bundle → small Docker image.
  output: 'standalone',
  reactStrictMode: true,
  poweredByHeader: false,
  // gzip for SSR HTML/JSON (nginx can do brotli in front).
  compress: true,
  assetPrefix: cdnUrl,

  images: {
    // Next.js negotiates AVIF first, then WebP, from the Accept header of the browser.
    formats: ['image/avif', 'image/webp'],
    deviceSizes: [360, 640, 828, 1080, 1280],
    imageSizes: [96, 160, 256, 400],
    minimumCacheTTL: 60 * 60 * 24 * 30, // 30 days
    remotePatterns: [
      remote(apiUrl),
      ...(process.env.NEXT_PUBLIC_IMAGES_CDN_URL ? [remote(new URL(process.env.NEXT_PUBLIC_IMAGES_CDN_URL))] : []),
    ],
  },

  async headers() {
    return [
      {
        // Hashed build assets never change → cache forever (browser + CDN).
        source: '/_next/static/:path*',
        headers: [{ key: 'Cache-Control', value: 'public, max-age=31536000, immutable' }],
      },
    ];
  },
};

export default nextConfig;
