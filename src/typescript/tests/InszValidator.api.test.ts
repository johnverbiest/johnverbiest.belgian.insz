import {InszNumber, InszValidator, Sex, ValidationError} from "../src";

// Behaviour of the public API that the shared JSON vectors cannot express.
describe("InszValidator API behaviour", () => {
    const VALID = "85073003328";          // RN, 1985-07-30, male
    const INVALID_DATE = "99023100195";   // valid checksum, 31 February 1999
    const BAD_CHECKSUM = "85073003329";

    describe("static method can be used as a plain function", () => {
        test("as a callback", () => {
            const results = [VALID, BAD_CHECKSUM].map(InszValidator.Validate);
            expect(results.map(r => r.isValid)).toEqual([true, false]);
        });

        test("when destructured", () => {
            const {Validate} = InszValidator;
            expect(Validate(VALID).isValid).toBe(true);
        });

        test("instance and static method agree", () => {
            expect(new InszValidator().Validate(VALID)).toEqual(InszValidator.Validate(VALID));
        });
    });

    describe("input that is not a string, a number or an InszNumber", () => {
        test.each([null, undefined, {}, [], true])("%p is reported as not a number instead of throwing", (value) => {
            const result = InszValidator.Validate(value as any);
            expect(result.isValid).toBe(false);
            expect(result.validationErrors).toEqual([ValidationError.InputIsNotANumber]);
            expect(result.inszNumber).toBeUndefined();
        });

        test.each([-1, -85073003328, 1.5, NaN, Infinity, Number.MAX_SAFE_INTEGER * 4])("number %p is reported as not a number", (value) => {
            const result = InszValidator.Validate(value);
            expect(result.isValid).toBe(false);
            expect(result.validationErrors).toEqual([ValidationError.InputIsNotANumber]);
        });

        test("a number with more than 11 digits has the wrong length", () => {
            const result = InszValidator.Validate(123456789012);
            expect(result.validationErrors).toEqual([ValidationError.InputIsWrongLength]);
        });

        test("a number is padded with leading zeros to 11 digits", () => {
            // 00 01 01 001 05: a valid post-2000 RN whose numeric value has only 8 digits
            const result = InszValidator.Validate(10100105);
            expect(result.isValid).toBe(true);
            expect(result.inszNumber?.toString()).toBe("00010100105");
        });

        test("an InszNumber is validated by its value", () => {
            const first = InszValidator.Validate(VALID).inszNumber!;
            expect(InszValidator.Validate(first).isValid).toBe(true);
        });
    });

    describe("the returned InszNumber is consistent with the result", () => {
        test("an invalid date does not produce a number that claims to be valid", () => {
            const result = InszValidator.Validate(INVALID_DATE);
            expect(result.isValid).toBe(false);
            expect(result.validationErrors).toEqual([ValidationError.DateIsInvalid]);
            expect(result.inszNumber?.isValid).toBe(false);
        });

        test("a wrong checksum still returns the number, flagged as invalid", () => {
            const result = InszValidator.Validate(BAD_CHECKSUM);
            expect(result.validationErrors).toEqual([ValidationError.ChecksumIsInvalid]);
            expect(result.inszNumber).toBeDefined();
            expect(result.inszNumber!.value).toBe(85073003329);
            expect(result.inszNumber!.hasBeenValidated).toBe(true);
            expect(result.inszNumber!.isValid).toBe(false);
        });

        test("derived values are null for an invalid number", () => {
            const number = InszValidator.Validate(BAD_CHECKSUM).inszNumber!;
            expect([number.isBis, number.birthDate, number.birthYear, number.sex]).toEqual([null, null, null, null]);
            expect(number.toFormattedString()).toBeNull();
        });

        test("a valid number exposes everything", () => {
            const number = InszValidator.Validate(VALID).inszNumber!;
            expect(number.isValid).toBe(true);
            expect(number.isBis).toBe(false);
            expect(number.birthYear).toBe(1985);
            expect(number.sex).toBe(Sex.Male);
            expect(number.toFormattedString()).toBe("85.07.30-033.28");
        });
    });

    describe("birthDate is a calendar date, not a local timestamp", () => {
        test("it is midnight UTC of the birth date, whatever the local time zone", () => {
            const birthDate = InszValidator.Validate(VALID).inszNumber!.birthDate!;
            expect(birthDate.toISOString()).toBe("1985-07-30T00:00:00.000Z");
            expect([birthDate.getUTCFullYear(), birthDate.getUTCMonth() + 1, birthDate.getUTCDate()]).toEqual([1985, 7, 30]);
        });
    });

    describe("InszNumber", () => {
        test("is immutable", () => {
            const number = InszValidator.Validate(VALID).inszNumber!;
            expect(() => { (number as any).isValid = false; }).toThrow(TypeError);
            expect(Object.isFrozen(number)).toBe(true);
        });

        test("can be constructed unvalidated from a number", () => {
            const number = new InszNumber(85073003328);
            expect(number.hasBeenValidated).toBe(false);
            expect(number.isValid).toBeNull();
            expect(number.toString()).toBe("85073003328");
            expect(number.toFormattedString()).toBeNull();
        });

        test.each([-1, 1.5, NaN, 100000000000])("rejects the number %p", (value) => {
            expect(() => new InszNumber(value)).toThrow(RangeError);
        });

        test.each(["abc", "123456789012", "-5", ""])("rejects the string %p", (value) => {
            expect(() => new InszNumber(value)).toThrow(RangeError);
        });
    });
});
