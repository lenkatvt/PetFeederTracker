import { Bell, BellOff } from "lucide-react";
import { QueryGate } from "@/components/QueryGate";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useDevice, useSendTest, useTurnOffDevice, useTurnOnDevice } from "@/hooks/useReminders";
import { useTranslations } from "@/hooks/useTranslations";
import type { DeviceState } from "@/services/reminderService";

/** Turns notifications on or off for the device someone is using now. */
export function DeviceCard() {
  const t = useTranslations();

  return (
    <Card className="mt-5">
      <CardContent className="flex flex-col items-start gap-4">
        <h2 className="text-xl">{t.reminders.device}</h2>
        <QueryGate query={useDevice()} errorText={t.reminders.loadFailed}>
          {(state) => <DeviceButtons state={state} />}
        </QueryGate>
      </CardContent>
    </Card>
  );
}

function DeviceButtons({ state }: { state: DeviceState }) {
  const t = useTranslations();
  const turnOn = useTurnOnDevice();
  const turnOff = useTurnOffDevice();
  const test = useSendTest();
  const isBusy = turnOn.isPending || turnOff.isPending;

  return (
    <>
      <p role="status" className="text-muted-foreground">
        {t.reminders.states[state]}
      </p>
      {state === "off" && (
        <Button disabled={isBusy} onClick={() => turnOn.mutate()}>
          <Bell aria-hidden />
          {t.reminders.turnOn}
        </Button>
      )}
      {state === "on" && (
        <div className="flex flex-wrap gap-3">
          <Button variant="secondary" disabled={test.isPending} onClick={() => test.mutate()}>
            <Bell aria-hidden />
            {t.reminders.test}
          </Button>
          <Button variant="secondary" disabled={isBusy} onClick={() => turnOff.mutate()}>
            <BellOff aria-hidden />
            {t.reminders.turnOff}
          </Button>
        </div>
      )}
      <p role="status">{state === "on" && test.isSuccess && t.reminders.testSent}</p>
      {(turnOn.isError || turnOff.isError || test.isError) && (
        <p role="alert" className="text-destructive">
          {test.isError ? t.reminders.testFailed : t.reminders.changeFailed}
        </p>
      )}
    </>
  );
}
