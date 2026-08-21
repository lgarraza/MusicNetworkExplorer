import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./features/home/home-container.component').then((m) => m.HomeContainerComponent),
  },
  {
    path: 'search-results/:query',
    loadComponent: () =>
      import('./features/search-results/containers/search-results-container.component').then(
        (m) => m.SearchResultsContainerComponent,
      ),
  },
  {
    path: 'artist/:slug/:mbId',
    loadComponent: () =>
      import('./features/artist-detail/containers/artist-detail-container.component').then(
        (m) => m.ArtistDetailContainerComponent,
      ),
  },
  {
    path: 'band/:mbid',
    loadComponent: () =>
      import('./features/band-detail/containers/band-detail-container.component').then(
        (m) => m.BandDetailContainerComponent,
      ),
  },
  {
    path: 'graph',
    loadComponent: () =>
      import('./features/graph/containers/graph-container.component').then((m) => m.GraphContainerComponent),
  },
  {
    path: '**',
    redirectTo: '',
  },
];
