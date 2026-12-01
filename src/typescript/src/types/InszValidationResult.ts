import {InszNumber} from "./InszNumber";
import {ValidationError} from "./ValidationError";

export interface InszValidationResult {
    /** True when the input is a valid INSZ number. */
    readonly isValid: boolean;
    /**
     * The parsed number. Present as soon as the input consists of exactly 11 digits (flagged `isValid: false` when a
     * check fails); absent when the input is not a number or has the wrong length.
     */
    readonly inszNumber?: InszNumber;
    /** All errors found, in the order checksum, date, sequence number. Empty for a valid number. */
    readonly validationErrors: ValidationError[];
}
