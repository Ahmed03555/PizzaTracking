import TrackingView from './TrackingView';

/** Thin server wrapper; the live part is a client component (SignalR). */
export default async function OrderTrackingPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <TrackingView orderId={id} />;
}
