import type { RouteObject } from 'react-router-dom'
import { Layout } from './components/Layout'
import { ProtectedRoute } from './components/ProtectedRoute'
import { ComingSoonPage } from './pages/ComingSoonPage'
import { EditProfilePage } from './pages/EditProfilePage'
import { ErrorPage } from './pages/ErrorPage'
import { HomePage } from './pages/HomePage'
import { LoginPage } from './pages/LoginPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { ProfilePage } from './pages/ProfilePage'
import { RegisterPage } from './pages/RegisterPage'
import { SearchPage } from './pages/SearchPage'
import { EditTrackPage, NewTrackPage } from './pages/TrackFormPage'

export const routes: RouteObject[] = [
  {
    element: <Layout />,
    children: [
      {
        errorElement: <ErrorPage />,
        children: [
          { index: true, element: <HomePage /> },
          { path: 'login', element: <LoginPage /> },
          { path: 'register', element: <RegisterPage /> },
          {
            element: <ProtectedRoute />,
            children: [
              { path: 'profile/edit', element: <EditProfilePage /> },
              { path: 'profile/:userId', element: <ProfilePage /> },
              { path: 'tracks/new', element: <NewTrackPage /> },
              { path: 'tracks/:trackId/edit', element: <EditTrackPage /> },
              { path: 'search', element: <SearchPage /> },
              { path: 'feed', element: <ComingSoonPage title="Feed" description="Posts from the musicians you follow will appear here." /> },
              { path: 'messages', element: <ComingSoonPage title="Messages" description="Private conversations with other musicians will appear here." /> },
            ],
          },
          {
            element: <ProtectedRoute roles={['Administrator']} />,
            children: [
              { path: 'admin', element: <ComingSoonPage title="Administration" description="Managing users, genres, posts and reports will be available here." /> },
            ],
          },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
]
