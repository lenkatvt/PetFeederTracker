/** From Monday to Sunday, as the API names them. */
export const DAYS = [
  "Monday",
  "Tuesday",
  "Wednesday",
  "Thursday",
  "Friday",
  "Saturday",
  "Sunday",
] as const;

export const FOOD_UNITS = ["Gram", "Milliliter", "Piece"] as const;

export const FEEDING_KINDS = ["Meal", "Snack"] as const;
export const FEEDING_STATUSES = ["Planned", "Soon", "Overdue", "Partial", "Completed"] as const;

/** What needs attention first comes first. */
export const BY_URGENCY: FeedingStatus[] = ["Overdue", "Soon", "Partial", "Planned", "Completed"];

export type FeedingStatus = (typeof FEEDING_STATUSES)[number];
export type Day = (typeof DAYS)[number];
export type FoodUnit = (typeof FOOD_UNITS)[number];
