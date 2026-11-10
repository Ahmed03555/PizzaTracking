import Link from 'next/link';

export default function Header() {
  return (
    <header className="header">
      <Link href="/" className="brand">
        🍕 PizzaTracking
      </Link>
      <nav className="header-nav">
        <Link href="/cart">Cart</Link>
        <Link href="/login">Login</Link>
      </nav>
    </header>
  );
}
