import { Link } from "react-router";
import { buttonVariants } from "@/components/ui/button";
import { useTranslations } from "@/hooks/useTranslations";

export function NotFoundPage() {
  const t = useTranslations();

  return (
    <>
      <h1 className="mb-5 text-3xl">{t.notFound.title}</h1>
      <Link to="/" className={buttonVariants()}>
        {t.notFound.home}
      </Link>
    </>
  );
}
