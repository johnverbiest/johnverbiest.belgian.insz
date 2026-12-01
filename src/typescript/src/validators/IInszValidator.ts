import {InszNumber} from "../types/InszNumber";
import {InszValidationResult} from "../types/InszValidationResult";

export interface IInszValidator {
    /**
     * Validates a Belgian INSZ number. Never throws: input that is not a string, a number or an {@link InszNumber}
     * is reported as {@link ValidationError.InputIsNotANumber}.
     */
    Validate(insz: string | number | InszNumber): InszValidationResult;
}
