import { Link } from "react-router";
import { PageTitle } from "@/components/PageTitle";
import { buttonVariants } from "@/components/ui/button";
import { useTranslations } from "@/hooks/useTranslations";

export function NotFoundPage() {
  const t = useTranslations();

  return (
    <>
      <PageTitle className="mb-5">{t.notFound.title}</PageTitle>
      <Link to="/" className={buttonVariants()}>
        {t.notFound.home}
      </Link>
    </>
  );
}
