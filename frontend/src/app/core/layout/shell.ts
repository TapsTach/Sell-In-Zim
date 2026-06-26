import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { NgOptimizedImage } from '@angular/common';
import {
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map, startWith } from 'rxjs';
import { Role } from '../auth/auth-api';
import { AuthStore } from '../auth/auth-store';
import { BusinessApi } from '../business/business-api';

/** A leaf navigation entry — a single routed link. */
interface NavLink {
  label: string;
  icon: string;
  path: string;
  roles: Role[];
  /** Use exact active-matching for list/parent-prefix routes (e.g. /products vs /products/new). */
  exact?: boolean;
}

/** A collapsible parent row with child links. */
interface NavGroup {
  kind: 'group';
  key: string;
  label: string;
  icon: string;
  children: NavLink[];
}

/** A plain top-level link (no chevron, no children). */
interface NavSingle {
  kind: 'single';
  link: NavLink;
}

type NavEntry = NavGroup | NavSingle;

/** A resolved group whose children have already been filtered to the active role. */
interface VisibleGroup {
  kind: 'group';
  key: string;
  label: string;
  icon: string;
  children: NavLink[];
}

interface VisibleSingle {
  kind: 'single';
  link: NavLink;
}

type VisibleEntry = VisibleGroup | VisibleSingle;

const BACK_OFFICE: Role[] = ['Owner', 'Administrator', 'Manager'];

/**
 * Role-exclusive landing pages. Whichever one the current role can reach renders as a single
 * top-level link — they are never grouped together. Cashiers/StockClerks land on Products,
 * which already appears in the main nav, so they get no separate dashboard link.
 */
const DASHBOARD_LINKS: NavLink[] = [
  { label: 'Dashboard', icon: 'ti-layout-dashboard', path: '/dashboard', roles: BACK_OFFICE, exact: true },
];

/** Main navigation. Settings/admin entries live in {@link ADMIN_ENTRIES}. */
const NAV_ENTRIES: NavEntry[] = [
  {
    kind: 'single',
    link: {
      label: 'Products',
      icon: 'ti-package',
      path: '/products',
      roles: ['Owner', 'Administrator', 'Manager', 'StockClerk'],
      exact: true,
    },
  },
  {
    kind: 'single',
    link: {
      label: 'Inventory',
      icon: 'ti-stack-2',
      path: '/inventory',
      roles: ['Owner', 'Administrator', 'Manager', 'StockClerk'],
      exact: true,
    },
  },
  {
    kind: 'single',
    link: {
      label: 'Marketplace',
      icon: 'ti-building-store',
      path: '/marketplace',
      roles: ['Owner', 'Administrator', 'Manager'],
      exact: true,
    },
  },
  {
    kind: 'single',
    link: {
      label: 'Customers',
      icon: 'ti-users',
      path: '/customers',
      roles: ['Owner', 'Administrator', 'Manager', 'Cashier'],
      exact: true,
    },
  },
  {
    kind: 'single',
    link: {
      label: 'Point of Sale',
      icon: 'ti-cash-register',
      path: '/pos',
      roles: ['Owner', 'Administrator', 'Manager', 'Cashier'],
      exact: true,
    },
  },
  {
    kind: 'single',
    link: {
      label: 'Sales',
      icon: 'ti-receipt',
      path: '/sales',
      roles: ['Owner', 'Administrator', 'Manager', 'Cashier'],
      exact: true,
    },
  },
  {
    kind: 'single',
    link: {
      label: 'Reports',
      icon: 'ti-chart-bar',
      path: '/reports',
      roles: ['Owner', 'Administrator', 'Manager'],
      exact: true,
    },
  },
];

/** Admin/config entries pinned to the bottom of the sidebar, above the divider. */
const ADMIN_ENTRIES: NavEntry[] = [
  {
    kind: 'single',
    link: { label: 'Business', icon: 'ti-building-store', path: '/business', roles: ['Owner', 'Administrator'] },
  },
  {
    kind: 'single',
    link: { label: 'Users', icon: 'ti-user-cog', path: '/users', roles: ['Owner', 'Administrator'] },
  },
];

@Component({
  selector: 'app-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, NgOptimizedImage],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
})
export class Shell {
  private readonly store = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly businessApi = inject(BusinessApi);

  protected readonly menuOpen = signal(false);

  /** Current router URL, kept in sync with navigation so the active group auto-expands. */
  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((e): e is NavigationEnd => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
      startWith(this.router.url),
    ),
    { initialValue: this.router.url },
  );

  protected readonly businessName = computed(
    () => this.businessApi.profile.value()?.name ?? 'Sale In Zim',
  );

  /** The single role-exclusive landing link, if the current role has one. */
  protected readonly dashboardLink = computed<NavLink | null>(() => {
    const role = this.store.role();
    return role ? (DASHBOARD_LINKS.find((l) => l.roles.includes(role)) ?? null) : null;
  });

  protected readonly mainNav = computed(() => this.filterEntries(NAV_ENTRIES));

  /** Admin entries are all single links — expose them as links for simpler template typing. */
  protected readonly adminNav = computed<NavLink[]>(() => {
    const role = this.store.role();
    if (!role) {
      return [];
    }
    return ADMIN_ENTRIES.filter(
      (e): e is NavSingle => e.kind === 'single' && e.link.roles.includes(role),
    ).map((e) => e.link);
  });

  /** Key of the group containing the active route, if any (drives auto-expand). */
  private readonly activeGroupKey = computed<string | null>(() => {
    const url = this.currentUrl();
    for (const entry of this.mainNav()) {
      if (entry.kind === 'group' && entry.children.some((c) => this.isActive(c, url))) {
        return entry.key;
      }
    }
    return null;
  });

  /**
   * The user's manual accordion selection, layered on top of the active-route group:
   *   - `undefined`: no manual override — the active-route group (if any) is open.
   *   - a group key: that group was explicitly opened.
   *   - `null`: an explicit "nothing open" (the active group's toggle was clicked to collapse it).
   *
   * Keyed on {@link activeGroupKey} via `linkedSignal` so that navigating into a different group
   * resets the manual override back to `undefined` ("route group wins" — the route's group opens).
   */
  private readonly manuallyOpened = linkedSignal<string | null, string | null | undefined>({
    source: this.activeGroupKey,
    computation: () => undefined,
  });

  /** The single group key that is open (accordion), or null when everything is collapsed. */
  protected readonly openGroupKey = computed<string | null>(() => {
    const manual = this.manuallyOpened();
    return manual === undefined ? this.activeGroupKey() : manual;
  });

  protected readonly username = this.store.username;
  protected readonly role = this.store.role;

  protected readonly initials = computed(() => {
    const name = this.store.username() || this.store.email();
    return name.slice(0, 2).toUpperCase();
  });

  protected isExpanded(key: string): boolean {
    return key === this.openGroupKey();
  }

  protected toggleGroup(key: string): void {
    // Accordion: clicking the open group collapses it (explicit null); clicking any other group
    // opens it and—because only one key is tracked—closes whatever was open.
    this.manuallyOpened.set(this.openGroupKey() === key ? null : key);
  }

  protected toggleMenu(): void {
    this.menuOpen.update((open) => !open);
  }

  protected closeMenu(): void {
    this.menuOpen.set(false);
  }

  protected async signOut(): Promise<void> {
    this.menuOpen.set(false);
    await this.store.signOut();
    await this.router.navigate(['/sign-in']);
  }

  private filterEntries(entries: NavEntry[]): VisibleEntry[] {
    const role = this.store.role();
    if (!role) {
      return [];
    }
    const result: VisibleEntry[] = [];
    for (const entry of entries) {
      if (entry.kind === 'single') {
        if (entry.link.roles.includes(role)) {
          result.push({ kind: 'single', link: entry.link });
        }
        continue;
      }
      const children = entry.children.filter((c) => c.roles.includes(role));
      if (children.length > 0) {
        result.push({
          kind: 'group',
          key: entry.key,
          label: entry.label,
          icon: entry.icon,
          children,
        });
      }
    }
    return result;
  }

  private isActive(link: NavLink, url: string): boolean {
    const path = url.split('?')[0].split('#')[0];
    return link.exact ? path === link.path : path === link.path || path.startsWith(link.path + '/');
  }
}
