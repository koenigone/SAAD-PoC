import type { MouseEvent } from 'react';
import { icons } from '../assets';
import { navigate } from '../hooks/useRoute';
import type { Route } from '../types';

interface NavigationProps {
  route: Route;
  isDesktop: boolean;
}

const navigationLinks = [
  {
    route: '/register',
    label: 'Register',
    active: icons.registerActive,
    inactive: icons.registerInactive,
  },
  {
    route: '/attendance',
    label: 'My attendance',
    active: icons.chartActive,
    inactive: icons.chartInactive,
  },
] as const;

const Navigation = ({ route, isDesktop }: NavigationProps) => {
  const handleNavigate = (e: MouseEvent<HTMLAnchorElement>, path: Route) => {
    // allow opening a link in a new tab
    if (e.metaKey || e.ctrlKey || e.shiftKey || e.button !== 0) return;

    e.preventDefault();
    navigate(path);
  };

  return (
    <nav className={isDesktop ? 'nav' : 'tab-bar'} aria-label="Main">
      {navigationLinks.map(link => {
        const isActive = route === link.route;

        return (
          <a
            key={link.route}
            className={isDesktop ? undefined : 'tab'}
            href={link.route}
            aria-current={isActive ? 'page' : undefined}
            onClick={e => handleNavigate(e, link.route)}
          >
            {!isDesktop && <img src={isActive ? link.active : link.inactive} alt="" />}
            {link.label}
          </a>
        );
      })}
    </nav>
  );
};

export default Navigation;
