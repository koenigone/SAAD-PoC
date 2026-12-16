import { useEffect, useId, useRef, useState } from 'react';
import { initials } from '../utils/attendanceUtils';
import type { UserRole } from '../types';
import Button from './common/button';

interface UserMenuProps {
  name: string;
  role: UserRole;
  onSignOut: () => void;
}

const UserMenu = ({ name, role, onSignOut }: UserMenuProps) => {
  const [isOpen, setIsOpen] = useState(false);
  const menuId = useId();
  const menuRef = useRef<HTMLDivElement>(null);

  // close the menu on escape or when clicking outside
  useEffect(() => {
    if (!isOpen) return;

    const handleClose = (e: Event) => {
      if (e instanceof KeyboardEvent && e.key !== 'Escape') return;
      if (e.type === 'click' && menuRef.current?.contains(e.target as Node)) return;

      setIsOpen(false);
    };

    document.addEventListener('keydown', handleClose);
    document.addEventListener('click', handleClose);

    return () => {
      document.removeEventListener('keydown', handleClose);
      document.removeEventListener('click', handleClose);
    };
  }, [isOpen]);

  return (
    <div className="user-menu" ref={menuRef}>
      <button
        type="button"
        className="user-menu__button"
        aria-expanded={isOpen}
        aria-controls={menuId}
        onClick={() => setIsOpen(prev => !prev)}
      >
        <span className="avatar">
          <span aria-hidden="true">{initials(name)}</span>
          <span className="visually-hidden">
            Account menu for {name}, {role}
          </span>
        </span>
      </button>

      {isOpen && (
        <div id={menuId} className="user-menu__list">
          <Button onClick={onSignOut}>Sign out</Button>
        </div>
      )}
    </div>
  );
};

export default UserMenu;
