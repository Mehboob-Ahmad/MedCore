import type { NextConfig } from "next";

const isDev = process.env.NODE_ENV === 'development';

const cspHeader = `
    default-src 'self';
    script-src 'self' ${isDev ? "'unsafe-eval' " : ''}'unsafe-inline';
    style-src 'self' 'unsafe-inline';
    img-src 'self' blob: data:;
    font-src 'self';
    connect-src 'self' ${isDev ? 'ws://localhost:3000 wss://localhost:3000 http://localhost:5000 http://localhost:5188 ws://localhost:5188 ' : ''}https://api.medichp.com https://medichp.onrender.com;
    object-src 'none';
    base-uri 'self';
    form-action 'self';
    frame-ancestors 'none';
    ${isDev ? '' : 'upgrade-insecure-requests;'}
`;

const nextConfig: NextConfig = {
  /* config options here */
  output: process.env.VERCEL ? undefined : 'standalone',
  reactStrictMode: true,
  poweredByHeader: false,
  compress: true, // Gzip compression
  transpilePackages: ['@medichp/ui'],
  images: {
    remotePatterns: [
      {
        protocol: 'https',
        hostname: 'app.medichp.com',
      },
    ],
  },
  async rewrites() {
    const backendTarget = process.env.BACKEND_API_URL || (process.env.NODE_ENV === 'development' ? 'http://localhost:5188' : 'https://medichp.onrender.com');
    return [
      {
        source: '/api/:path*',
        destination: `${backendTarget}/api/:path*`,
      },
      {
        source: '/uploads/:path*',
        destination: `${backendTarget}/uploads/:path*`,
      },
    ];
  },
  async headers() {
    return [
      {
        source: '/(.*)',
        headers: [
          {
            key: 'Content-Security-Policy',
            value: cspHeader.replace(/\n/g, ''),
          },
          {
            key: 'X-DNS-Prefetch-Control',
            value: 'on'
          },
          {
            key: 'Strict-Transport-Security',
            value: 'max-age=63072000; includeSubDomains; preload'
          },
          {
            key: 'X-XSS-Protection',
            value: '1; mode=block'
          },
          {
            key: 'X-Frame-Options',
            value: 'DENY'
          },
          {
            key: 'X-Content-Type-Options',
            value: 'nosniff'
          },
          {
            key: 'Referrer-Policy',
            value: 'strict-origin-when-cross-origin'
          }
        ],
      },
    ]
  },
};

export default nextConfig;
