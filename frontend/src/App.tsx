import { Route, Routes } from "react-router";
import { CenteredMessage } from "@/components/CenteredMessage";
import { AppLayout } from "@/components/layout/AppLayout";
import { useAuth } from "@/hooks/useAuth";
import { useTranslations } from "@/hooks/useTranslations";
import { HomePage } from "@/pages/HomePage";
import { NotFoundPage } from "@/pages/NotFoundPage";
import { SettingsPage } from "@/pages/SettingsPage";
import { UnavailablePage } from "@/pages/UnavailablePage";
import { WelcomePage } from "@/pages/WelcomePage";

export default function App() {
  const { status } = useAuth();
  const t = useTranslations();

  if (status === "loading") {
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
        <Route path="settings" element={<SettingsPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
