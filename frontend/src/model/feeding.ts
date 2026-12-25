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

export type Day = (typeof DAYS)[number];
export type FoodUnit = (typeof FOOD_UNITS)[number];
