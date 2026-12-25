import { Download, Trash2 } from "lucide-react";
import { Link } from "react-router";
import { ConfirmButton } from "@/components/ConfirmButton";
import { QueryGate } from "@/components/QueryGate";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useDeleteAccount, useExportAccount } from "@/hooks/useProfile";
import { useGroups } from "@/hooks/useGroups";
import { useTranslations } from "@/hooks/useTranslations";
import { isOnlyOwner, type Group } from "@/model/schemas";

/** Lets users take their data with them, and be forgotten. */
export function DataCard() {
  const t = useTranslations();
  const exportAccount = useExportAccount();

  return (
    <Card className="mt-5">
      <CardContent className="flex flex-col items-start gap-4">
        <h2 className="text-xl">{t.account.data}</h2>
        <p className="text-muted-foreground">{t.account.exportText}</p>
        <Button
          variant="secondary"
          disabled={exportAccount.isPending}
          onClick={() => exportAccount.mutate()}
        >
          <Download aria-hidden />
          {t.account.export}
        </Button>
        <p role="status">{exportAccount.isSuccess && t.account.exported}</p>
        {exportAccount.isError && (
          <p role="alert" className="text-destructive">
            {t.account.exportFailed}
          </p>
        )}
        <h3 className="w-full border-t pt-4 text-lg">{t.account.delete}</h3>
        <QueryGate query={useGroups()} errorText={t.groups.loadFailed}>
          {(groups) => <DeleteAccount groups={groups} />}
        </QueryGate>
      </CardContent>
    </Card>
  );
}

function DeleteAccount({ groups }: { groups: Group[] }) {
  const t = useTranslations();
  const deleteAccount = useDeleteAccount();
  // These would be left without an owner. A group without other people simply disappears.
  const blocking = groups.filter((group) => group.members.length > 1 && isOnlyOwner(group));

  if (blocking.length > 0) {
    return (
      <>
        <p>{t.account.onlyOwner}</p>
        <ul className="list-disc pl-6">
          {blocking.map(({ id, name }) => (
            <li key={id} className="py-1">
              <Link to={`/connections/${id}`} className="font-bold text-primary underline">
                {name}
              </Link>
            </li>
          ))}
        </ul>
      </>
    );
  }

  return (
    <>
      <p className="text-muted-foreground">{t.account.deleteText}</p>
      <ConfirmButton
        button={<Button variant="destructive" />}
        title={t.account.deleteTitle}
        text={t.account.deleteWarning}
        confirm={t.account.deleteConfirm}
        failed={t.account.deleteFailed}
        // Also busy after success, until the login page appears.
        mutation={{
          isPending: deleteAccount.isPending || deleteAccount.isSuccess,
          isError: deleteAccount.isError,
        }}
        onConfirm={() => deleteAccount.mutate()}
      >
        <Trash2 aria-hidden />
        {t.account.delete}
      </ConfirmButton>
    </>
  );
}
