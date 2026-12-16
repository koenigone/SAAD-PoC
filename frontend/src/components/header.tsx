import { icons } from '../assets';
import { userManager } from '../auth/auth';
import type { UserRole } from '../types';
import UserMenu from './userMenu';

interface HeaderProps {
  name: string;
  role: UserRole;
  isDesktop: boolean;
}

const Header = ({ name, role, isDesktop }: HeaderProps) => {
  const handleSignOut = () => {
    void userManager.signoutRedirect();
  };

  return (
    <header className={isDesktop ? 'header' : 'app-bar'}>
      <span className="brand">
        <img src={isDesktop ? icons.shield28 : icons.shield24} alt="" />
        {isDesktop ? 'Attendance Monitoring' : 'Attendance'}
      </span>

      {isDesktop ? (
        <div className="header-account">
          <span className="header-user">
            {name} - {role}
          </span>
          <button type="button" className="header-signout" onClick={handleSignOut}>
            Sign out
          </button>
        </div>
      ) : (
        <UserMenu name={name} role={role} onSignOut={handleSignOut} />
      )}
    </header>
  );
};

export default Header;
