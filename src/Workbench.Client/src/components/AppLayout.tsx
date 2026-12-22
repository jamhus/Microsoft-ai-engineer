import { NavLink, Outlet } from 'react-router-dom';
import { navItems } from '../navItems';

const AppLayout = () => {
  return (
    <div className="d-flex min-vh-100">
      <aside
        className="d-flex flex-column flex-shrink-0 p-3 text-bg-dark"
        style={{ width: 260 }}
      >
        <span className="fs-4 fw-semibold mb-3 px-2">AI Engineer Workbench</span>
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

      {/* minWidth 0 lets wide content (code blocks) scroll inside its box instead of widening the page. */}
      <main className="flex-grow-1 p-4 bg-body-tertiary" style={{ minWidth: 0 }}>
        <div className="mx-auto" style={{ maxWidth: 1200 }}>
          <Outlet />
        </div>
      </main>
    </div>
  );
};

export default AppLayout;
