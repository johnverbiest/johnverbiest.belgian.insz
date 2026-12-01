import {IInszValidator} from "./IInszValidator";
import {InszNumber} from "../types/InszNumber";
import {InszValidationResult} from "../types/InszValidationResult";
import {ValidationError} from "../types/ValidationError";
import {Sex} from "../types/Sex";

enum ChecksumMode {
    Before2000,
    After2000
}

enum MonthKind {
    /** Rijksregisternummer: month 00-12 (00 = unknown month). */
    Rn,
    /** BIS, sex unknown at issuance: month field 20-32 (20 = unknown month). */
    BisSexUnknown,
    /** BIS, sex known at issuance: month field 40-52 (40 = unknown month). */
    BisSexKnown,
    /** BIS created without basic identification data (KB 22 June 2010, Art. 5/1): month field 61-72, date = creation date. */
    BisCreationDate,
    /** Not a defined encoding. */
    Invalid
}

interface DateData {
    birthDate: Date | null;
    birthYear: number | null;
}

/**
 * Validates Belgian INSZ / NISS numbers (Rijksregisternummer and BIS).
 * The rules and their official sources are documented in docs/BelgiumRegistryRules.md.
 */
export class InszValidator implements IInszValidator {

    Validate(insz: string | number | InszNumber): InszValidationResult {
        return InszValidator.Validate(insz);
    }

    /**
     * Validates an INSZ number. This method never throws and does not depend on `this`, so it can be passed around as a callback.
     *
     * Flow: the input is normalised (a string loses spaces, `-`, `.`, `/`, `_` and surrounding ASCII whitespace); anything but
     * the digits 0-9 is {@link ValidationError.InputIsNotANumber}; anything but 11 digits is
     * {@link ValidationError.InputIsWrongLength}. For 11 digits all errors are collected, in the order checksum, date,
     * sequence number. The date is only evaluated when the check digits are valid (the century comes from the checksum).
     */
    static Validate(inszInput: string | number | InszNumber): InszValidationResult {
        const insz = InszValidator.normalize(inszInput);

        if (insz === null || !/^[0-9]*$/.test(insz)) {
            return {isValid: false, validationErrors: [ValidationError.InputIsNotANumber]};
        }
        if (insz.length !== 11) {
            return {isValid: false, validationErrors: [ValidationError.InputIsWrongLength]};
        }

        const value = parseInt(insz, 10);
        const validationErrors: ValidationError[] = [];

        const mode = InszValidator.getChecksumMode(insz);
        if (mode === null) {
            validationErrors.push(ValidationError.ChecksumIsInvalid);
        }

        const monthKind = InszValidator.getMonthKind(parseInt(insz.substring(2, 4), 10));

        let dateData: DateData | null = null;
        if (mode !== null) {
            dateData = InszValidator.interpretDate(insz, monthKind, mode);
            if (dateData === null) {
                validationErrors.push(ValidationError.DateIsInvalid);
            }
        }

        const sequenceNumber = parseInt(insz.substring(6, 9), 10);
        const isBis = monthKind === MonthKind.BisSexUnknown || monthKind === MonthKind.BisSexKnown || monthKind === MonthKind.BisCreationDate;
        // RN: 001-998 (IT000). BIS: 000-999 are all valid (KSZ "Registries: concepten en regels" par. 4.1).
        if (!isBis && (sequenceNumber < 1 || sequenceNumber > 998)) {
            validationErrors.push(ValidationError.InvalidSequenceNumber);
        }

        if (validationErrors.length > 0 || dateData === null) {
            return {
                isValid: false,
                validationErrors,
                inszNumber: new InszNumber(value, true, false, null, null, null, null)
            };
        }

        return {
            isValid: true,
            validationErrors: [],
            inszNumber: new InszNumber(
                value, true, true, isBis, dateData.birthDate, dateData.birthYear,
                InszValidator.getSex(monthKind, sequenceNumber))
        };
    }

    /**
     * The sex. RN: parity of the sequence number. BIS: parity only when the sex was known at issuance; for BIS numbers
     * with an unknown sex and for creation-date numbers (Art. 5/1 says nothing about sex) it cannot be derived.
     */
    private static getSex(monthKind: MonthKind, sequenceNumber: number): Sex {
        if (monthKind === MonthKind.BisSexUnknown || monthKind === MonthKind.BisCreationDate) {
            return Sex.Unknown;
        }
        return sequenceNumber % 2 === 0 ? Sex.Female : Sex.Male;
    }

    private static getMonthKind(monthField: number): MonthKind {
        if (monthField <= 12) return MonthKind.Rn;
        if (monthField >= 20 && monthField <= 32) return MonthKind.BisSexUnknown;
        if (monthField >= 40 && monthField <= 52) return MonthKind.BisSexKnown;
        if (monthField >= 61 && monthField <= 72) return MonthKind.BisCreationDate;
        return MonthKind.Invalid;
    }

    private static isValidCalendarDate(year: number, month: number, day: number): boolean {
        const date = new Date(Date.UTC(year, month - 1, day));
        return date.getUTCFullYear() === year && date.getUTCMonth() + 1 === month && date.getUTCDate() === day;
    }

    private static calendarDate(year: number, month: number, day: number): Date {
        return new Date(Date.UTC(year, month - 1, day));
    }

    /**
     * Interprets the YYMMDD part. Returns null when it is not a valid encoding.
     * See docs/BelgiumRegistryRules.md sections 2.2, 3.3 and 3.4 for the sources of every rule.
     */
    private static interpretDate(insz: string, monthKind: MonthKind, mode: ChecksumMode): DateData | null {
        const yearTwoDigits = parseInt(insz.substring(0, 2), 10);
        const monthField = parseInt(insz.substring(2, 4), 10);
        const day = parseInt(insz.substring(4, 6), 10);
        const year = (mode === ChecksumMode.Before2000 ? 1900 : 2000) + yearTwoDigits;

        // YY 00 with a non-zero day part is the fictitious unknown date (IT000: 01-00-1900 / 01-00-2000), its overflow, or
        // the BIS unknown-year series: no year can be asserted.
        const yearForUnknownMonth = yearTwoDigits === 0 && day >= 1 ? null : year;

        switch (monthKind) {
            case MonthKind.Rn:
                // Unknown month: month 00; on overflow the day part is part of the counter (00-99).
                if (monthField === 0) {
                    return {birthDate: null, birthYear: yearForUnknownMonth};
                }
                // Known month, unknown day (yyMM00): KSZ practice, the law prescribes YY 00 00. Only the year is exposed.
                if (day === 0) {
                    return {birthDate: null, birthYear: year};
                }
                return InszValidator.isValidCalendarDate(year, monthField, day)
                    ? {birthDate: InszValidator.calendarDate(year, monthField, day), birthYear: year}
                    : null;

            case MonthKind.BisCreationDate:
                // The date is the creation date of the number, not a birth date: it must be real, but nothing is exposed.
                return InszValidator.isValidCalendarDate(year, monthField - 60, day)
                    ? {birthDate: null, birthYear: null}
                    : null;

            case MonthKind.BisSexUnknown:
            case MonthKind.BisSexKnown: {
                const month = monthKind === MonthKind.BisSexUnknown ? monthField - 20 : monthField - 40;
                // KB 8 Feb 1991 Art. 5: unknown day/month => month field 20/40; when the series is exhausted the sixth digit is
                // increased (no upper bound is stated), so any day part is accepted.
                if (month === 0) {
                    return {birthDate: null, birthYear: yearForUnknownMonth};
                }
                // KSZ practice replaces an unknown day/month by 01, so a known month needs a real calendar date.
                return InszValidator.isValidCalendarDate(year, month, day)
                    ? {birthDate: InszValidator.calendarDate(year, month, day), birthYear: year}
                    : null;
            }

            default:
                return null;
        }
    }

    /** The century follows from the check digits: ordinary checksum = 19xx (18xx is indistinguishable), prefixed `2` = 20xx. */
    private static getChecksumMode(insz: string): ChecksumMode | null {
        const base = parseInt(insz.substring(0, 9), 10);
        const check = parseInt(insz.substring(9, 11), 10);

        if (97 - (base % 97) === check) return ChecksumMode.Before2000;
        if (97 - ((2000000000 + base) % 97) === check) return ChecksumMode.After2000;
        return null;
    }

    /** Returns the input as a string, or null when the input is not a string, a safe non-negative integer or an InszNumber-like value. */
    private static normalize(inszInput: unknown): string | null {
        if (typeof inszInput === "string") {
            return inszInput
                .replace(/[ \-./_]+/g, "")
                .replace(/^[\t\n\v\f\r]+|[\t\n\v\f\r]+$/g, "");
        }
        if (typeof inszInput === "number") {
            return Number.isSafeInteger(inszInput) && inszInput >= 0
                ? inszInput.toString().padStart(11, '0')
                : null;
        }
        if (typeof inszInput === "object" && inszInput !== null && typeof (inszInput as {value?: unknown}).value === "number") {
            return InszValidator.normalize((inszInput as {value: number}).value);
        }
        return null;
    }
}
