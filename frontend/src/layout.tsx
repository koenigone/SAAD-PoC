import type { ReactNode } from 'react';
import Header from './components/header';
import Navigation from './components/navigation';
import useIsDesktop from './hooks/useIsDesktop';
import type { Route, UserProfile, UserRole } from './types';

interface LayoutProps {
  me: UserProfile;
  role: UserRole;
  route: Route;
  children: ReactNode;
}

const Layout = ({ me, role, route, children }: LayoutProps) => {
  const isDesktop = useIsDesktop();
  const navigation = role === 'Student' && <Navigation route={route} isDesktop={isDesktop} />;

  return (
    <div className="app">
      <a className="skip-link" href="#main">
        Skip to main content
      </a>

      <Header name={me.displayName} role={role} isDesktop={isDesktop} />

      {/* desktop navigation */}
      {isDesktop && navigation}

      <main key={isDesktop ? 'desktop' : 'mobile'} id="main" tabIndex={-1}>
        {children}
      </main>

      {/* mobile tabs */}
      {!isDesktop && navigation}
    </div>
  );
};

export default Layout;
