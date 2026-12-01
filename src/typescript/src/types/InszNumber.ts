import {Sex} from "./Sex";

const MAX_VALUE = 99999999999; // 11 digits

/**
 * A Belgian INSZ / NISS / Rijksregister / BIS number.
 *
 * Instances are immutable. Use {@link InszValidator.Validate} to obtain a validated instance; the derived values
 * (`isBis`, `birthDate`, `birthYear`, `sex`) are only filled in for a valid number and are `null` otherwise.
 */
export class InszNumber {
    /** The number as an integer (leading zeros are not stored, see {@link toString}). */
    readonly value: number;
    /** True when the number is the result of a validation. */
    readonly hasBeenValidated: boolean;
    /** The outcome of the validation, or `null` when the number has not been validated. */
    readonly isValid: boolean | null;
    /** True for a BIS number, false for a Rijksregisternummer; `null` unless the number is valid. */
    readonly isBis: boolean | null;
    /**
     * The birth date as a calendar date: midnight UTC of that day (use `getUTC*` or `toISOString()`, never the local getters).
     * `null` unless the number is valid and encodes a complete real date.
     */
    readonly birthDate: Date | null;
    /** The birth year, when it can be asserted; `null` otherwise. */
    readonly birthYear: number | null;
    /** The sex; `null` unless the number is valid. {@link Sex.Unknown} when it cannot be derived. */
    readonly sex: Sex | null;

    /**
     * Creates an unvalidated number.
     * @throws RangeError when the value is not an integer between 0 and 99999999999 (11 digits).
     */
    constructor(value: number | string);
    /** @internal Used by the validator to create a validated number. */
    constructor(
        value: number,
        hasBeenValidated: boolean,
        isValid: boolean | null,
        isBis: boolean | null,
        birthDate: Date | null,
        birthYear: number | null,
        sex: Sex | null
    );
    constructor(
        value: number | string,
        hasBeenValidated: boolean = false,
        isValid: boolean | null = null,
        isBis: boolean | null = null,
        birthDate: Date | null = null,
        birthYear: number | null = null,
        sex: Sex | null = null
    ) {
        this.value = InszNumber.parseValue(value);
        this.hasBeenValidated = hasBeenValidated;
        this.isValid = isValid;
        this.isBis = isBis;
        this.birthDate = birthDate;
        this.birthYear = birthYear;
        this.sex = sex;
        Object.freeze(this);
    }

    /** The number as 11 digits, with leading zeros. */
    toString(): string {
        return this.value.toString().padStart(11, '0');
    }

    /** The number formatted as `YY.MM.DD-SSS.CC`, or `null` when the number is not valid. */
    toFormattedString(): string | null {
        if (this.isValid !== true) return null;
        const s = this.toString();
        return `${s.substring(0, 2)}.${s.substring(2, 4)}.${s.substring(4, 6)}-${s.substring(6, 9)}.${s.substring(9, 11)}`;
    }

    private static parseValue(value: number | string): number {
        if (typeof value === "string") {
            if (!/^[0-9]{1,11}$/.test(value)) {
                throw new RangeError(`'${value}' is not a number of 1 to 11 digits`);
            }
            return parseInt(value, 10);
        }
        if (!Number.isSafeInteger(value) || value < 0 || value > MAX_VALUE) {
            throw new RangeError(`${value} is not an integer between 0 and ${MAX_VALUE}`);
        }
        return value;
    }
}
