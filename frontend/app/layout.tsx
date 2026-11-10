import type { Metadata, Viewport } from 'next';
import Header from '@/components/Header';
import './globals.css';

export const metadata: Metadata = {
  title: 'PizzaTracking – order & track your pizza live',
  description: 'Order pizza online and follow it from the oven to your door in real time.',
};

export const viewport: Viewport = { themeColor: '#dc2626', width: 'device-width', initialScale: 1 };

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en">
      <head>
        {/* Open the connections early → faster first API call / map tiles. */}
        <link rel="preconnect" href={process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5229'} />
        <link rel="dns-prefetch" href="https://tile.openstreetmap.org" />
      </head>
      <body>
        <Header />
        <main className="container">{children}</main>
      </body>
    </html>
  );
}
