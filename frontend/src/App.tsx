import { useIsRestoring } from "@tanstack/react-query";
import { Route, Routes } from "react-router";
import { CenteredMessage } from "@/components/CenteredMessage";
import { AppLayout } from "@/components/layout/AppLayout";
import { useAuth } from "@/hooks/useAuth";
import { useInvitationToken } from "@/hooks/useInvitationToken";
import { useTranslations } from "@/hooks/useTranslations";
import { AnimalFormPage } from "@/pages/AnimalFormPage";
import { AnimalPage } from "@/pages/AnimalPage";
import { AnimalsPage } from "@/pages/AnimalsPage";
import { ConnectionsPage } from "@/pages/ConnectionsPage";
import { FeedingPage } from "@/pages/FeedingPage";
import { GroupPage } from "@/pages/GroupPage";
import { HomePage } from "@/pages/HomePage";
import { InvitePage } from "@/pages/InvitePage";
import { NotFoundPage } from "@/pages/NotFoundPage";
import { RegisterFeedingPage } from "@/pages/RegisterFeedingPage";
import { SchedulePage } from "@/pages/SchedulePage";
import { SettingsPage } from "@/pages/SettingsPage";
import { SpeciesPage } from "@/pages/SpeciesPage";
import { UnavailablePage } from "@/pages/UnavailablePage";
import { WelcomePage } from "@/pages/WelcomePage";

export default function App() {
  const { status } = useAuth();
  const isRestoring = useIsRestoring();
  const t = useTranslations();
  // Here, so an invitation is kept before the user leaves to log in.
  useInvitationToken();

  if (status === "loading" || isRestoring) {
    return (
      <CenteredMessage>
        <p role="status">{t.common.loading}</p>
      </CenteredMessage>
    );
  }
  if (status === "unavailable") return <UnavailablePage />;
  if (status === "anonymous") return <WelcomePage />;

  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<HomePage />} />
        <Route path="animals" element={<AnimalsPage />} />
        <Route path="animals/new" element={<AnimalFormPage />} />
        <Route path="animals/:id" element={<AnimalPage />} />
        <Route path="animals/:id/edit" element={<AnimalFormPage />} />
        <Route path="animals/:id/schedule" element={<SchedulePage />} />
        <Route path="animals/:id/species" element={<SpeciesPage />} />
        <Route path="feeding" element={<FeedingPage />} />
        <Route path="feeding/new" element={<RegisterFeedingPage />} />
        <Route path="connections" element={<ConnectionsPage />} />
        <Route path="connections/:id" element={<GroupPage />} />
        <Route path="invite" element={<InvitePage />} />
        <Route path="settings" element={<SettingsPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
