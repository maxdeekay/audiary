import { lazy, Suspense } from "react";
import { BrowserRouter, Routes, Route, Navigate } from "react-router-dom";

import Home from "./home";
import ProtectedRoute from "./components/protected-route";
import Layout from "./components/layout";
import { Spinner } from "./components/ui/spinner";
import "./App.css";

const Auth = lazy(() => import("./auth"));
const Collections = lazy(() => import("./collections"));
const CollectionDetail = lazy(
  () => import("./collections/collection-detail"),
);
const AlbumDetail = lazy(() => import("./collections/album-detail"));
const Search = lazy(() => import("./search"));
const Challenges = lazy(() => import("./challenges"));
const Following = lazy(() => import("./following"));
const UserProfile = lazy(() => import("./users"));

export default function App() {
  return (
    <BrowserRouter>
      <Suspense
        fallback={
          <div className="flex justify-center items-center h-dvh">
            <Spinner className="size-8" />
          </div>
        }
      >
        <Routes>
          <Route
            element={
              <ProtectedRoute>
                <Layout />
              </ProtectedRoute>
            }
          >
            <Route path="/" element={<Home />} />
            <Route path="/search" element={<Search />} />
            <Route path="/collections" element={<Collections />} />
            <Route
              path="/collections/:collectionId"
              element={<CollectionDetail />}
            />
            <Route
              path="/collections/:collectionId/albums/:albumId"
              element={<AlbumDetail />}
            />
            <Route path="/challenges" element={<Challenges />} />
            <Route path="/following" element={<Following />} />
            <Route path="/users/:userId" element={<UserProfile />} />
          </Route>

          <Route path="/auth" element={<Auth />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </Suspense>
    </BrowserRouter>
  );
}
