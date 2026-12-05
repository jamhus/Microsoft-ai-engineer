import { NavLink, Outlet } from 'react-router-dom';
import { navItems } from '../navItems';

/**
 * Persistent shell: dark sidebar navigation + content area.
 * Pure Bootstrap 5 utility classes, no component library.
 */
export default function AppLayout() {
  return (
    <div className="d-flex min-vh-100">
      <aside
        className="d-flex flex-column flex-shrink-0 p-3 text-bg-dark"
        style={{ width: 260 }}
      >
        <span className="fs-5 fw-semibold mb-3 px-2">AI Engineer Workbench</span>
        <ul className="nav nav-pills flex-column mb-auto gap-1">
          {navItems.map((item) => (
            <li className="nav-item" key={item.path}>
              <NavLink
                to={item.path}
                className={({ isActive }) =>
                  `nav-link d-flex align-items-center gap-2 ${isActive ? 'active' : 'text-white'}`
                }
              >
                <i className={`bi ${item.icon}`} aria-hidden="true" />
                <span>{item.label}</span>
              </NavLink>
            </li>
          ))}
        </ul>
      </aside>

      <main className="flex-grow-1 p-4 bg-body-tertiary">
        <Outlet />
      </main>
    </div>
  );
}
