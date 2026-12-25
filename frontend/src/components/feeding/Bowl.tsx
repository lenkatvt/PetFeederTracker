const EMPTY_Y = 34;
const FULL_Y = 10;

/** The food bowl fills up with what the animal ate today. The text next to it says the same. */
export function Bowl({ share }: { share: number }) {
  const y = EMPTY_Y - (EMPTY_Y - FULL_Y) * share;
  // The sides of the bowl lean inwards.
  const inset = (height: number) => (height - 8) * (7 / 26);

  return (
    <svg viewBox="0 0 60 38" aria-hidden className="w-15 shrink-0">
      {share > 0 && (
        <path
          d={`M${5 + inset(y)} ${y}H${55 - inset(y)}L${55 - inset(EMPTY_Y)} ${EMPTY_Y}H${5 + inset(EMPTY_Y)}z`}
          className={share === 1 ? "fill-success-foreground" : "fill-mango"}
        />
      )}
      <path
        d="M4 8h52l-7 27H11z"
        fill="none"
        strokeWidth="3"
        strokeLinejoin="round"
        className="stroke-foreground"
      />
    </svg>
  );
}
