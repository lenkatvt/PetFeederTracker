import { expect, it } from "vitest";
import { animalFormSchema, type AnimalFormInput } from "@/model/schemas";

const form: AnimalFormInput = {
  name: " Max ",
  speciesCode: "dog",
  birthDate: "",
  sex: "Unknown",
  weight: "",
  weightUnit: "kg",
  colors: "",
  breed: "",
  notes: "",
  medicalNotes: "",
};

it("turns empty fields into nothing", () => {
  expect(animalFormSchema.parse(form)).toEqual({
    name: "Max",
    speciesCode: "dog",
    birthDate: null,
    sex: "Unknown",
    weightGrams: null,
    colors: null,
    breed: null,
    notes: null,
    medicalNotes: null,
  });
});

it.each([
  ["29,5", "kg", 29_500],
  ["4.2", "kg", 4200],
  ["120", "g", 120],
] as const)("reads a weight of %s %s", (weight, weightUnit, grams) => {
  expect(animalFormSchema.parse({ ...form, weight, weightUnit }).weightGrams).toBe(grams);
});

it.each(["abc", "-1", "0", "1,2,3", "9999"])("refuses a weight of %s kg", (weight) => {
  const result = animalFormSchema.safeParse({ ...form, weight });

  expect(result.error?.issues[0].path).toEqual(["weight"]);
});

it("refuses a birth date in the future", () => {
  expect(animalFormSchema.safeParse({ ...form, birthDate: "2999-01-01" }).success).toBe(false);
});
