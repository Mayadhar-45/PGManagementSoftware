import { DatePipe } from '@angular/common';
import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Title } from '@angular/platform-browser';
import {
  ActivatedRoute,
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { Subscription, filter } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { PropertyContextService } from '../services/property-context.service';
import { SubscriptionApiService } from '../services/subscription-api.service';

type NavIconKey =
  | 'dashboard'
  | 'properties'
  | 'rooms'
  | 'tenants'
  | 'rent'
  | 'expenses'
  | 'reports'
  | 'subscription'
  | 'settings';

interface NavItem {
  label: string;
  shortLabel: string;
  route: string;
  testId: string;
  icon: NavIconKey;
  group: 'operations' | 'account';
  primaryMobile?: boolean;
}

const SIDEBAR_STORAGE_KEY = 'pg_manager_sidebar_collapsed';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app-shell.component.html',
  styleUrl: './app-shell.component.css',
})
export class AppShellComponent implements OnInit, OnDestroy {
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly titleService = inject(Title);
  protected readonly authService = inject(AuthService);
  protected readonly propertyContext = inject(PropertyContextService);
  protected readonly subscriptionApi = inject(SubscriptionApiService);

  private routeSub?: Subscription;

  protected readonly sidebarCollapsed = signal(this.readCollapsedState());
  protected readonly mobileDrawerOpen = signal(false);
  protected readonly notificationsOpen = signal(false);
  protected readonly profileMenuOpen = signal(false);
  protected readonly quickSearch = signal('');
  protected readonly pageTitle = signal('Dashboard');

  protected readonly navItems: NavItem[] = [
    { label: 'Dashboard', shortLabel: 'Home', route: '/dashboard', testId: 'nav-dashboard', icon: 'dashboard', group: 'operations', primaryMobile: true },
    { label: 'Properties', shortLabel: 'PGs', route: '/properties', testId: 'nav-properties', icon: 'properties', group: 'operations' },
    { label: 'Rooms & Beds', shortLabel: 'Rooms', route: '/rooms', testId: 'nav-rooms', icon: 'rooms', group: 'operations', primaryMobile: true },
    { label: 'Tenants', shortLabel: 'Tenants', route: '/tenants', testId: 'nav-tenants', icon: 'tenants', group: 'operations', primaryMobile: true },
    { label: 'Rent & Payments', shortLabel: 'Rent', route: '/rent', testId: 'nav-rent', icon: 'rent', group: 'operations', primaryMobile: true },
    { label: 'Expenses', shortLabel: 'Expenses', route: '/expenses', testId: 'nav-expenses', icon: 'expenses', group: 'operations' },
    { label: 'Reports', shortLabel: 'Reports', route: '/reports', testId: 'nav-reports', icon: 'reports', group: 'operations' },
    { label: 'Subscription', shortLabel: 'Plan', route: '/subscription', testId: 'nav-subscription', icon: 'subscription', group: 'account' },
    { label: 'Settings', shortLabel: 'Settings', route: '/settings', testId: 'nav-settings', icon: 'settings', group: 'account' },
  ];

  protected readonly operationsNav = this.navItems.filter((item) => item.group === 'operations');
  protected readonly accountNav = this.navItems.filter((item) => item.group === 'account');
  protected readonly primaryMobileItems = this.navItems.filter((item) => item.primaryMobile);

  protected readonly searchResults = computed(() => {
    const q = this.quickSearch().trim().toLowerCase();
    if (!q) {
      return [];
    }
    return this.navItems.filter((item) => item.label.toLowerCase().includes(q));
  });

  protected readonly userInitials = computed(() => {
    const name = this.authService.currentUser()?.fullName?.trim() || 'PG';
    const parts = name.split(/\s+/);
    return parts.length >= 2
      ? `${parts[0][0]}${parts[1][0]}`.toUpperCase()
      : name.slice(0, 2).toUpperCase();
  });

  ngOnInit(): void {
    this.propertyContext.refreshProperties();
    this.subscriptionApi.refreshCurrent();
    this.subscriptionApi.refreshNotifications();
    this.syncTitleFromRoute();

    this.routeSub = this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => {
        this.syncTitleFromRoute();
        this.closeOverlays();
      });
  }

  ngOnDestroy(): void {
    this.routeSub?.unsubscribe();
  }

  protected toggleSidebar(): void {
    this.sidebarCollapsed.update((prev) => {
      const next = !prev;
      localStorage.setItem(SIDEBAR_STORAGE_KEY, String(next));
      return next;
    });
  }

  protected onPropertySwitch(propertyId: string): void {
    this.propertyContext.selectProperty(propertyId);
  }

  protected toggleDrawer(): void {
    this.notificationsOpen.set(false);
    this.profileMenuOpen.set(false);
    this.mobileDrawerOpen.update((open) => !open);
  }

  protected closeDrawer(): void {
    this.mobileDrawerOpen.set(false);
  }

  protected toggleNotifications(): void {
    this.profileMenuOpen.set(false);
    this.notificationsOpen.update((open) => !open);
    if (this.notificationsOpen()) {
      this.subscriptionApi.refreshNotifications();
    }
  }

  protected toggleProfileMenu(): void {
    this.notificationsOpen.set(false);
    this.profileMenuOpen.update((open) => !open);
  }

  protected closeOverlays(): void {
    this.notificationsOpen.set(false);
    this.profileMenuOpen.set(false);
    this.mobileDrawerOpen.set(false);
  }

  protected markNotificationRead(id: string): void {
    this.subscriptionApi.markNotificationRead(id).subscribe({ error: () => {} });
  }

  protected jumpToSearchItem(route: string): void {
    this.quickSearch.set('');
    void this.router.navigate([route]);
  }

  protected onSearchEnter(): void {
    const first = this.searchResults()[0];
    if (first) {
      this.jumpToSearchItem(first.route);
    }
  }

  protected logout(): void {
    this.closeOverlays();
    this.subscriptionApi.clear();
    this.authService.logout();
  }

  private syncTitleFromRoute(): void {
    let route = this.activatedRoute;
    while (route.firstChild) {
      route = route.firstChild;
    }
    const title = route.snapshot.data['title'] as string | undefined;
    if (title) {
      this.pageTitle.set(title);
      this.titleService.setTitle(`${this.authService.organizationName()} — ${title}`);
    }
  }

  private readCollapsedState(): boolean {
    return localStorage.getItem(SIDEBAR_STORAGE_KEY) === 'true';
  }
}
