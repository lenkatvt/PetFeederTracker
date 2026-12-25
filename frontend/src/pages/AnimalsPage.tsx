import { LayoutGrid, List, Plus } from "lucide-react";
import { useState } from "react";
import { Link } from "react-router";
import { PageTitle } from "@/components/PageTitle";
import { AnimalList } from "@/components/animals/AnimalList";
import { NoAnimals } from "@/components/animals/NoAnimals";
import { QueryGate } from "@/components/QueryGate";
import { Button, buttonVariants } from "@/components/ui/button";
import { useAnimals } from "@/hooks/useAnimals";
import { useTranslations } from "@/hooks/useTranslations";

const VIEW_KEY = "petfeeder.animalsView";

export function AnimalsPage() {
  const t = useTranslations();
  const animals = useAnimals();
  const [asGrid, setAsGrid] = useState(() => localStorage.getItem(VIEW_KEY) !== "list");

  function switchView() {
    localStorage.setItem(VIEW_KEY, asGrid ? "list" : "grid");
    setAsGrid(!asGrid);
  }

  return (
    <>
      <PageTitle className="mb-5">{t.animals.title}</PageTitle>
      <QueryGate query={animals} errorText={t.animals.loadFailed}>
        {(list) =>
          list.length === 0 ? (
            <NoAnimals />
          ) : (
            <>
              <div className="mb-4 flex flex-wrap gap-3">
                <Link
                  to="/animals/new"
                  className={buttonVariants({ className: "grow basis-40 sm:grow-0 sm:basis-auto" })}
                >
                  <Plus aria-hidden />
                  {t.animals.add}
                </Link>
                <Button
                  variant="outline"
                  className="size-12 px-0"
                  aria-label={asGrid ? t.animals.showAsList : t.animals.showAsGrid}
                  onClick={switchView}
                >
                  {asGrid ? <List aria-hidden /> : <LayoutGrid aria-hidden />}
                </Button>
              </div>
              <AnimalList animals={list} asGrid={asGrid} />
            </>
          )
        }
      </QueryGate>
    </>
  );
}
