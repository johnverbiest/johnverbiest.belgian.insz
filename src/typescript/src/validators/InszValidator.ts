import {IInszValidator} from "./IInszValidator";
import {InszNumber} from "../types/InszNumber";
import {InszValidationResult} from "../types/InszValidationResult";
import {ValidationError} from "../types/ValidationError";
import {Sex} from "../types/Sex";

enum InszMode {
    Pre2000,
    Post2000
}

export class InszValidator implements IInszValidator {
    
    Validate(insz: string | number | InszNumber): InszValidationResult {
        return InszValidator.Validate(insz);
    }
    
    static Validate(inszInput: string | number | InszNumber): InszValidationResult {
        // Get the string representation of the INSZ
        const insz = this.inszInputToString(inszInput);
        
        // Validate characters
        if (!this.validateCharacters(insz)) {
            return {
                isValid: false,
                validationErrors: [ValidationError.InputIsNotANumber],
            }
        }
        
        // Validate length
        if (insz.length !== 11) {
            return {
                isValid: false,
                validationErrors: [ValidationError.InputIsWrongLength],
            }
        }
        
        // Validate checksum and determine mode
        const mode = this.validateChecksumAndReturnMode(insz);
        if (mode === null) {
            return {
                isValid: false,
                validationErrors: [ValidationError.ChecksumIsInvalid],
            }
        }
        
        // Validate date and extract birth date data
        const birthDayData = this.validateDateAndReturnBirthDayData(insz, mode);
        if (birthDayData === null) {
            return {
                isValid: false,
                validationErrors: [ValidationError.DateIsInvalid],
                inszNumber: new InszNumber(parseInt(insz), true, true, null, null, null, null)
            }
        }
        
        // Validate sequence number and parse Sex
        const sex = this.validateSequenceNumberAndParseSex(insz, birthDayData.isBis, birthDayData.isSexUnknown);
        if (sex === null) {
            return {
                isValid: false,
                validationErrors: [ValidationError.InvalidSequenceNumber],
                inszNumber: new InszNumber(parseInt(insz), true, false, birthDayData.isBis, birthDayData.birthDate, birthDayData.birthYear, null)
            }
        }
        
        // If all validations passed, construct the InszNumber
        const inszNumber = new InszNumber(parseInt(insz), true, true, birthDayData.isBis, birthDayData.birthDate, birthDayData.birthYear, sex);
        
        return {
            isValid: true,
            validationErrors: [],
            inszNumber: inszNumber,
        };
    }
    
    /**
     * Validates the sequence number and derives the sex.
     * - RN: 001-998 (IT000); 000 and 999 are never assigned. Parity defines the sex (odd = male, even = female).
     * - BIS: 000-999 are all valid (KSZ "Registries: concepten en regels" par. 4.1: 001-999 odd, 000-998 even, 000-999 for unknown sex).
     *   Parity gives the sex only when the sex was known at issuance (month field 40-52).
     */
    private static validateSequenceNumberAndParseSex(insz: string, isBis: boolean, isSexUnknown: boolean): Sex | null {
        const seqNumberPart = parseInt(insz.substring(6, 9));
        if (isNaN(seqNumberPart)) {
            return null;
        }
        if (!isBis && (seqNumberPart < 1 || seqNumberPart > 998)) {
            return null;
        }
        
        return isSexUnknown
            ? Sex.Unknown
            : (seqNumberPart % 2 === 0) 
                ? Sex.Female
                : Sex.Male;
    }
    
    private static isValidCalendarDate(year: number, month: number, day: number): boolean {
        const date = new Date(year, month - 1, day);
        return date.getFullYear() === year && date.getMonth() + 1 === month && date.getDate() === day;
    }
    
    /**
     * Interprets the YYMMDD part. See docs/BelgiumRegistryRules.md (sections 2.2, 3.3 and 3.4) for the sources.
     * Returns null when the date part is not a valid encoding.
     */
    private static validateDateAndReturnBirthDayData(insz: string, mode: InszMode): { birthDate: Date | null; isBis: boolean, birthYear: number | null, isSexUnknown: boolean } | null {
        const yearTwoDigits = parseInt(insz.substring(0, 2));
        const monthField = parseInt(insz.substring(2, 4));
        const day = parseInt(insz.substring(4, 6));
        const year = mode === InszMode.Pre2000 ? 1900 + yearTwoDigits : 2000 + yearTwoDigits;
        
        const isRrn = monthField >= 0 && monthField <= 12;
        const isBisSexUnknown = monthField >= 20 && monthField <= 32;
        const isBisSexKnown = monthField >= 40 && monthField <= 52;
        // KB 22 June 2010, Art. 5/1: no basic identification data known => first group is the creation date, month + 60.
        const isBisCreationDate = monthField >= 61 && monthField <= 72;
        
        if (isRrn) {
            // IT000 / IT101 / KSZ par. 4.1: unknown month => month 00, and (on overflow) the day part becomes part of the counter (00-99).
            if (monthField === 0) {
                // YY 00 00 01.. is the fictitious unknown date (01-00-1900 / 01-00-2000) or its overflow: no year can be asserted.
                const yearKnown = !(yearTwoDigits === 0 && day >= 1);
                return { isBis: false, isSexUnknown: false, birthYear: yearKnown ? year : null, birthDate: null };
            }
            // KSZ par. 4.1: month known, day unknown => yyMM00. Only the year is exposed.
            if (day === 0) {
                return { isBis: false, isSexUnknown: false, birthYear: year, birthDate: null };
            }
            if (!this.isValidCalendarDate(year, monthField, day)) {
                return null;
            }
            return { isBis: false, isSexUnknown: false, birthYear: year, birthDate: new Date(year, monthField - 1, day) };
        }
        
        if (isBisCreationDate) {
            // The date is a creation date, not a birth date: expose neither a birth date nor a birth year. The decree says nothing about sex, so it is reported as Unknown.
            if (!this.isValidCalendarDate(year, monthField - 60, day)) {
                return null;
            }
            return { isBis: true, isSexUnknown: true, birthYear: null, birthDate: null };
        }
        
        if (!(isBisSexUnknown || isBisSexKnown)) { // Invalid month field
            return null;
        }
        
        const isSexUnknown = isBisSexUnknown;
        const month = isSexUnknown ? monthField - 20 : monthField - 40;
        
        // KB 8 Feb 1991, Art. 5: unknown day/month => month field 20/40 and date digits 4-6 zero; unknown year => 00 20/40 01.
        // When the series is exhausted the sixth digit is increased (no upper bound is stated), so any day part is accepted.
        if (month === 0) {
            const yearKnown = !(yearTwoDigits === 0 && day >= 1);
            return { isBis: true, isSexUnknown: isSexUnknown, birthYear: yearKnown ? year : null, birthDate: null };
        }
        
        // Known month: a real calendar date (KSZ practice: unknown day/month are replaced by 01).
        if (!this.isValidCalendarDate(year, month, day)) {
            return null;
        }
        return { isBis: true, isSexUnknown: isSexUnknown, birthYear: year, birthDate: new Date(year, month - 1, day) };
    }
    
    private static validateChecksumAndReturnMode(insz: string): InszMode | null {
        const numberPart = insz.substring(0, 9);
        const checksumPart = parseInt(insz.substring(9, 11), 10);
        
        const numberValue = parseInt(numberPart, 10);
        
        const pre2000Checksum = 97 - (numberValue % 97);
        if (pre2000Checksum === checksumPart) {
            return InszMode.Pre2000;
        }
        
        const post2000Checksum = 97 - ((2000000000 + numberValue) % 97);
        if (post2000Checksum === checksumPart) {
            return InszMode.Post2000;
        }
        
        return null;
    }
    
    private static validateCharacters(insz: string): boolean {
        const inszRegex = /^\d*$/;
        return inszRegex.test(insz);
    }
    
    private static inszInputToString(inszInput: string | number | InszNumber): string {
        if (typeof inszInput === 'string') {
            return inszInput
                .replace(/[ \-./_]+/g, "");
        } else if (typeof inszInput === 'number') {
            return inszInput.toString().padStart(11, '0');
        } else {
            return this.inszInputToString(inszInput.value);
        }
    }
}