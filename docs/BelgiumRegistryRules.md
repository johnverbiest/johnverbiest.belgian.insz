# Belgium Registry Rules

Normative rules for validating and parsing the Belgian **INSZ** identifiers:
- **RN** – *Rijksregisternummer* for persons registered in the National Register.
- **BIS** – number assigned by the **Kruispuntbank van de Sociale Zekerheid (KSZ/BCSS)** for persons **not** registered in the National Register.

All rules below are tied to **official Belgian government sources** (IBZ/Rijksregister, KSZ/BCSS, Royal Decrees). Each source has an id (`[S1]`, `[S2]`, …) that is defined in [section 8](#8-official-sources-and-verification-status); that section also says which sources were read in full and which could not be verified. Where an official source is silent or two official sources disagree, this document says so instead of guessing.

> ⚠️ **Privacy/GDPR**: INSZ/RN/BIS are special personal identifiers under Belgian law. Store and process them only when you have a lawful basis and strictly minimize exposure in logs, analytics, and test datasets.

---

## 1) Scope and terminology

- **INSZ / NISS** is the umbrella identifier used in social security. It always has **11 digits**. For people in the National Register, the INSZ **equals the RN**; for others, the INSZ is a **BIS** number assigned by KSZ. `[S10]` (*“Het INSZ komt overeen met het rijksregisternummer.”* / *“Aan werknemers die niet in het Rijksregister opgenomen zijn, wordt een bis-nummer toegekend uit het bis-register van de Kruispuntbank van de Sociale Zekerheid.”*); see also `[S9]`
- Within social security, the INSZ is the “sleutel” (key) for data exchange; it is either an RN or a BIS. `[S7]`
- Structure used by KSZ: `yyMMddcccss` — `yy` year, `MM` month, `dd` day, `ccc` counter (sequence number), `ss` check digits. `[S6]`
- **The birth date cannot be derived from the INSZ.** KSZ states: *“Het is belangrijk te weten dat de geboortedatum niet kan worden afgeleid uit het INSZ. De geboortedatum is een apart gegeven.”* `[S6]` The birth date encoded in a number is only a best-effort inference, especially for BIS numbers and incomplete dates.

---

## 2) RN (Rijksregisternummer)

**Layout (digits only)**: `YYMMDDXXXCC`. Separators may appear on printed media (`yy.MM.dd-ccc.ss`), but KSZ web services never use them. `[S6]`

### 2.1 Structure, sequence, checksum

- `YYMMDD` = birth date (year, month, day); `XXX` = sequence number for persons born on the same day; `CC` = check digits over the first nine digits. `[S1 p.1]`
- **Sequence parity**: **even ⇒ female, odd ⇒ male**; allocated **001–997 (male)** and **002–998 (female)**. `000` and `999` are not assigned for RN. `[S1 p.1]` `[S6]`  
  For an RN the parity *defines* the sex; there is no separate sex field to match it against. A change of sex produces a **new** RN (*“Wanneer een persoon met een Rijksregisternummer verandert van geslacht, zal een nieuw Rijksregisternummer worden aangemaakt.”* `[S6]`); for a BIS number no new number is issued, so BIS parity can be out of date.  
  **The law gives no ranges**: the KB of 3 April 1984 (Art. 3) only says that women get an even and men an odd sequence number and that the numbering restarts for persons born in or after 2000 `[S11]`. The ranges `001–997` / `002–998` come from the IBZ and KSZ documents only.
- **Check digits**: `CC = 97 − (base9 mod 97)` with `base9 = YYMMDDXXX`. For persons **born in or after 2000** a `2` is placed in front of the nine digits (`2000000000 + base9`) before taking `mod 97`. `[S1 p.3–4]` `[S6]`; legal basis: KB of 3 April 1984, Art. 4 (the `2` rule added by the KB of 25 Nov 1997) `[S11]`.
- **Century**: files **18xx and 19xx use the same check-digit series**, 20xx uses another one (*“Voor de dossiers 18xx en 19xx wordt het controlegetal uit dezelfde reeks getrokken. Voor de dossiers 20xx wordt het controlegetal uit een andere reeks getrokken.”* `[S1 p.3]`).
  - A number that passes the **ordinary** check ⇒ report **1900s**; a number that passes **only with the `2` prefix** ⇒ report **2000s**. (The two checks can never both pass: `2 000 000 000 mod 97 = 68 ≠ 0`.)
  - **Limitation**: the checksum cannot distinguish 1800s from 1900s, so a person born in the 1800s is reported 100 years too late. This cannot be fixed from the number alone. (Calendar validity is unaffected: 1800 and 1900 are both non-leap years.)

### 2.2 Incomplete, unknown and overflow dates

When the birth date is incomplete, or when the counter of a real birth date is used up, the Rijksregister issues numbers whose date part contains zeros. The **law** (KB of 3 April 1984 `[S11]`) and the IBZ instructions (`[S1]`, `[S2]`) agree with each other; the KSZ document `[S6]` additionally describes a `yyMM00` form that the law does not mention. The validators follow the law and also accept the KSZ form, so that no number reported as issued is rejected:

- **Legal basis — KB of 3 April 1984, Art. 5, first paragraph** (as replaced by the KB of 6 Nov 2007, in force 21 Jan 2008) `[S11]`: *“Als voor een persoon de dag of de maand van de geboorte niet gekend zijn of als de even of oneven reeksnummers voor een bepaalde geboortedatum uitgeput zijn, wordt de geboortedatum als volgt samengesteld : - de eerste twee cijfers duiden het geboortejaar aan, het derde, vierde, vijfde en zesde cijfer worden voorgesteld door het cijfer nul;”* ⇒ **`YY 00 00`** whenever the day **or** the month is unknown. (The 1984 original already said this for an unknown day or month; the 2007 amendment added the exhausted-series case.)  
  Art. 1, second paragraph (as amended 2007): *“Een eerste groep van dit nummer bestaat uit zes cijfers en stelt de geboortedatum voor of in de gevallen bedoeld in artikel 5, eerste en tweede lid, het geboortejaar.”* — the legal basis for exposing the year of a `YY0000` number. (It does not cover the unknown-year case of the third paragraph.)  
  `[S2]` (IT101) and `[S1]` repeat the rule (positions 3–6 zero) and give the example **`40 00 00 953 – 81`**.
- **`yyMM00` — KSZ practice, not in the law** — `[S6]` (KSZ, “Overloop en onvolledige geboortedatum”): the number has the form **`yyMM00cccss` if the month is known**, otherwise `yy0000cccss`. The law and the IBZ texts prescribe zeros in positions 3–6 and do **not** mention a retained month. Because KSZ operates the registers and reports this form, it **is accepted** (only the year is exposed) — a permissive choice, **not** an authoritative rule.
- **Counter exhausted** — KB 1984 Art. 5, first paragraph (2007) makes `YY 00 00` also the number for a *real* birth date whose series is full; the second paragraph says: *“Wanneer de mogelijkheden van het reeksnummer uitgeput zijn, wordt bij een nieuwe inschrijving het zesde cijfer van de geboortedatum met één eenheid verhoogd en wordt terzelfdertijd de inschrijving in het reeksnummer van bij de aanvang hervat.”* `[S11]` Same in IT101 (*“het zesde cijfer … vermeerderd met 1”*) `[S2]` and the CBSS manual p.17 `[S9]`. IT000 p.2 shows the mechanism for the incomplete-date series: after `40 00 00 953-81` the day becomes `01` with the sequence restarting at `001` (**`40 00 01 001 – 33`**), then day `02` *“…enzovoort”* (and so on). `[S1 p.2]`  
  `[S6]` is explicit about the consequence: for `yy0000cccss` numbers *“zal bij overloop van de teller het daggedeelte deel beginnen uitmaken van de teller … de structuur van deze nummers wordt `yy00cccccss`. Opgelet, in deze gevallen is het daggedeelte niet beperkt tot het 31 maar kan het van 00 tot 99 gaan.”* ⇒ with **month `00`, the day field can be `00`–`99`**.
- **The `00 00` family also holds persons with a fully known birth date** — when the series of a real date is full, a number with `00.00` is created automatically (*“Wanneer de reeksen … met de combinatie 01.01 voor de geboortemaand en -dag opgebruikt zijn, wordt automatisch een fictief identificatienummer gecreëerd met 00.00.”* `[S9]`; same overflow rule in `[S2]` and, since 2008, in the law `[S11]`). The real birth date is then stored separately in IT101, whose year must equal the year in the number (*“Het geboortejaar moet in overeenstemming zijn met het jaar in het identificatienummer”* `[S2]`). Hence: for `YY ≠ 00` the year of such a number **is** the birth year, but no month/day can be derived.
- **Birth year unknown (RN)** — `[S2]`: *“Indien het geboortejaar van een persoon niet gekend is, zijn de eerste vijf cijfers van de geboortedatum nullen en is het zesde cijfer een 1.”* ⇒ `00 00 01`.
- **Birth date completely unknown (RN)** — `[S1 p.3]`: *“Wanneer geen enkel gegeven van de geboortedatum bekend is, moet de fictieve datum 01001900 of 01002000 gebruikt worden.”* ⇒ `YYMMDD = 000001`, century via the checksum.
- **Created by the civil-status database (DABS/BAEC)** — `[S7]` (NL): *“In sommige gevallen, wanneer het nationale registratienummer door de DABS (Databank voor de Akten van Burgerlijke Stand) wordt aangemaakt voor een persoon waarvan de geboortedatum niet bekend is, zal de dag > 31 zijn.”* (FR: *“…créé par la BAEC (Banque de données des Actes de l'État Civil) pour une personne dont la date de naissance n'est pas connue, le jour sera > 31”*.) The source does not say which month value such numbers carry; `[S6]` gives the RN day as `00–31`, except for the `yy00ccccc` overflow case (`00–99`). **Restricting “day > 31” to month `00` is therefore an inference** (the validators accept a day above 31 only with month `00`).
- **Administrative birth date** — `[S6]`: for an incomplete date of the form `yyyy-00-00` the network uses the notion of a *“(fictieve) administratieve geboortedatum”*, fixed on **1 July** of the birth year. This is a data convention, not part of the number.
- **Fictitious placeholder numbers** (`yyMMdd99900` / `yyMMdd00000`, and `00000199900` / `00000100000` for an unknown date) occur in some Rijksregister files, but *“Dit fictief nummer is geen geldig INSZ”* — they can never pass the mod-97 check (check digits `00` are impossible, because `97 − r` lies between 1 and 97) and must be **rejected**. IT021 (version 30.11.2017) describes the same fictitious numbers for children: the birth date followed by `999-00` for a boy and `000-00` for a girl `[S12]`. Since the introduction of DABS (2020) the Rijksregister creates real numbers instead. `[S6]`

**What the sources do not say** (do not infer):
- For `YY = 00`, `MM = 00` and day `≥ 02`, whether the person's year is “1900/2000 known” or “nothing known” (the year-unknown series `00 00 01, 02, …` and the overflow of the year-only series `00 00 00, 01, …` run into the same values; `[S6]` says the date cannot be derived from the number). A validator should not claim a birth year there. For `YY ≠ 00` the year can be exposed (see above).
- The largest day value ever issued.

### 2.3 Examples taken from the sources (covered by the shared test vectors)

`42.01.22 051-81` (man, 22 Jan 1942, `[S1 p.1]`), `40 00 00 953-81` (year only, `[S1 p.2]`), `40 00 01 001-33` (day `01` after exhaustion, `[S1 p.2]`).

---

## 3) BIS number

Same layout `YYMMDDXXXCC` and same mod-97 rule, with a **month offset**. Legal basis: **Koninklijk besluit van 8 februari 1991** `[S4]`, amended by the KB of 13 October 1998 `[S5]`. KSZ's technical document `[S6]` describes the practice.

### 3.1 Structure (KB Articles 1–4, `[S4]`)

- **Composition** (Art. 1): 11 digits — six-digit birth date (adjusted per Art. 2), three-digit sequence number, two-digit check number.
- **Month** (Art. 2): `MM = month + 40` if the sex is **known** at issuance, `MM = month + 20` if it is **unknown**. In practice: **21–32** (sex unknown) and **41–52** (sex known). `[S6]`
- **Sequence / parity** (Art. 3): the sequence number is the registration order in the first group; if the sex is known, **even ⇒ female, odd ⇒ male**.
- **Check number** (Art. 4): same mod-97 rule as RN; for persons born **in or after 2000** the `2` is prefixed to the nine digits (added by the KB of 13 Oct 1998 `[S5]`, shown as an amendment note on `[S4]`).
- **No reuse** (Art. 6, as replaced by KB 13 Oct 1998): an assigned number may not be reused. `[S4]` `[S5]`

### 3.2 Sequence number ranges — differ from RN

`[S6]`: *“ccc = de dagteller voor de geboortedag: oneven voor mannen (001-997 voor Rijksregister, **001-999 voor KSZ-registers**); even voor vrouwen (002-998 voor Rijksregister, **000-998 voor KSZ-registers**); (enkel voor KSZ-registers) natuurlijke getallen voor een onbekend geslacht (**000-999**).”*

⇒ For **BIS**, the sequence numbers **`000` and `999` are valid** (unlike RN). For BIS with unknown sex the parity carries no meaning.  
(`[S7]` says the BIS counter is odd “if the sex is not known at creation” — a simplification of the same rule; it does not restrict the range.)

### 3.3 Unknown day, month or year

Two official descriptions exist and **both must be accepted**:

- **KB 8 Feb 1991, Art. 5** `[S4]` (read via KSZ's consolidated text):
  - day **or** month unknown: the third digit is `4` (sex known) or `2` (sex unknown) and digits 4–6 are zero ⇒ month field `40`/`20`, day `00`;
  - year unknown: digits 1, 2, 4, 5 are zero, the third digit is `4`/`2`, the sixth digit is `1` ⇒ `00 40 01` / `00 20 01`;
  - when the sequence is exhausted, the **sixth digit is increased by one** and the sequence restarts. *Reading adopted here:* this sentence applies to both patterns, and no upper bound is stated, so for month fields `20`/`40` **any day part `00`–`99`** is accepted. If the year part is `00` and the day part is non-zero, no year is exposed (unknown-year series); otherwise the year is exposed.
- **KSZ practice, “Registries: concepten en regels” v3.14 (incl. revision 3.12 “Correctie Bisnummers voor onvolledige geboortedatum”)** `[S6]`: if day and/or month are unknown the unknown part is replaced by **`01`** (structure `yyMM01cccss`, with `MM` = month + 20/+40; if the month is unknown the month part is also `01`, i.e. month field `21`/`41`); when the counter of a date is full the **next date with free counter** is used (*“indien de teller voor 31 december 2020 vol is, kijken we naar de teller van 1 januari 2021”*). Such numbers therefore often carry an ordinary, valid calendar date that is **not** the person's real birth date.
  - The day range for BIS is **01–31** `[S6]`.
  - (`[S6]` prints the “month unknown” pattern as `yy02101cccss` / `yy4101cccss`. Only `yy4101cccss` has 11 digits — month field `41`, day `01` — so `yy02101` is a typo for `yy2101` (month field `21`, day `01`). No other source describes this pattern; the digit count is the only evidence for the reading.)

### 3.4 No basic identification data known — Article 5/1 (KB of 22 June 2010)

Inserted by the **KB of 22 June 2010** (BS 14 July 2010, numac 2010203741) `[S8]`. Verified against the official Belgisch Staatsblad text:

- §1 — *“Indien geen enkel basisidentificatie-gegeven gekend is op het moment van de toekenning van het nummer, bestaat het identificatienummer uit elf cijfers.”*
  - first group (6 digits): *“stelt de aanmaakdatum van het identificatienummer voor”* — the **creation date of the number**, not a birth date;
  - *“Het derde en vierde cijfer duiden de maand aan, **verhoogd met 60**.”* ⇒ month field **61–72**;
  - second group: `reeksnummer` = the person's registration order within the first group;
  - third group: `controlenummer`, *“vastgelegd in overeenstemming met artikel 4”* (which of the two check-digit variants applies to a creation date is not stated ⇒ accept either).
- §2 — *“basisidentificatiegegeven”* = name, first name, date of birth, place of birth and address.

Consequences: month `61–72` is a valid **BIS** month field. The date is a **creation date**: expose **no** birth date and **no** birth year. The decree says nothing about parity or sex (sex is not one of the “basic identification data”), so the sex is **not derivable** and is reported as `Unknown`. The sequence-number range for these numbers is not stated (assumption: `000–999` as for other BIS numbers, 3.2). The official French text (`[S8]`) reads *“Les troisième et quatrième chiffres indiquent le mois, augmenté de 60.”*  
The consolidated KB text on the KSZ site `[S4]` does **not yet include** this amendment (no Art. 5/1, no 2010 note); it is outdated on this point. The 2010 KB inserts only Art. 5/1; Art. 5 itself is unchanged.

---

## 4) INSZ overview in government portals

- **RSZ/SocialSecurity** (Dimona docs): structure `JJMMDD-sss-CG` (*“De structuur van het INSZ is de volgende: JJMMDD-sss-CG”*); parity of `sss` (*“oneven bij manen [sic], even bij vrouwen”*); *“MM = geboortemaand (verhoogd met 20 of 40 voor bis-nummers)”*; the INSZ *“moet ingevoerd worden zonder spaties”* and Dimona asks not to enter dashes or spaces (*“Voer niet in: 123-456-789-12 of 123 456 789 12”*). `[S10]` — Note: this page does not mention `+60`; it is a summary for employers, not a complete specification.
- **eHealth** (RRConsult business rules, v3.1 of 10/06/2022): a BIS number *“heeft dezelfde structuur als het rijksregisternummer, maar de maand wordt vermeerderd met 40 indien het geslacht … gekend is … of vermeerderd met 20 …”* `[S13]` (no mention of `+60`).
- **KSZ manual “Handleiding Rijksregister en KSZ”**: restates IT000/IT101 for the Rijksregister and describes BIS creation. `[S9]`

---

## 5) Implementation checklist (for validators/parsers)

1. **Normalize** *(implementation choice, not a source rule — the sources only say the INSZ is exchanged as 11 digits without separators)*: remove space, `-`, `.`, `/` and `_` anywhere, then trim surrounding tab, line feed, vertical tab, form feed and carriage return. The rest must consist **only of the ASCII digits `0–9`**: a sign, a letter, a non-ASCII digit or any other character makes the input *not a number*, as do `null`/`undefined` and a negative number. Then require **exactly 11 digits** (an empty input and any other length are *wrong length*). A wrong length or a non-digit stops the validation; otherwise all errors are collected in the order checksum, date, sequence number, and the date is only evaluated when the check digits are valid (the century comes from the checksum).
2. **Split**: `YYMMDD` (first 6), `XXX` (next 3), `CC` (last 2).
3. **Detect BIS vs RN** by the month field `MM`:
   - **20–32** ⇒ BIS, sex unknown at issuance (`realMonth = MM − 20`; `20` = month unknown, Art. 5);
   - **40–52** ⇒ BIS, sex known at issuance (`realMonth = MM − 40`; `40` = month unknown, Art. 5);
   - **61–72** ⇒ BIS created without any basic identification data (`realMonth = MM − 60`; the date is the *creation* date, Art. 5/1, see 3.4);
   - **00–12** ⇒ RN; anything else is invalid.
4. **Checksum** (mod-97 on the first nine digits): accept if the ordinary check **or** the `2`-prefixed check matches `CC`. For RN the matching branch implies the century (1900s vs 2000s; 1800s indistinguishable, see 2.1).
5. **Date rules**
   - RN, month `01–12`: a valid calendar date in the inferred century, a day above 31 is invalid (that a day above 31 occurs only with month `00` is an inference, 2.2). **Exception:** day `00` with a known month (`yyMM00`) is accepted and exposes only the year — this form comes from KSZ `[S6]` only; the law prescribes `YY 00 00` (2.2).
   - RN, month `00`: accepted for any day `00–99` (2.2); no `BirthDate`; birth year exposed only when it can be asserted (see “What the sources do not say” in 2.2). `YYMMDD = 000001` is the unknown-date number (no year).
   - BIS, month field `20`/`40` (real month 0): any day part `00–99` is accepted (3.3); no `BirthDate`; the year is exposed unless `YY = 00` with a non-zero day part.
   - BIS, month field `21–32`/`41–52`: a valid calendar date (KSZ practice replaces unknown day/month by `01`, 3.3); day `00` is **invalid**. Expose a `BirthDate` only as a best-effort inference.
   - BIS with month `61–72`: the six digits must form a valid calendar date (the creation date); expose **no** `BirthDate` and **no** `BirthYear`.
6. **Sequence** (`XXX`)
   - RN: `001–998`; `000` and `999` are invalid. Parity gives the sex.
   - BIS: `000–999` are valid; parity gives the sex only when the sex is known at issuance (month field 41–52 / `40`). For month `61–72` the sex is not derivable (`Unknown`).
7. **Output/inference**: `IsValid`, `IsBis`, `Sex` (`Male`, `Female`, `Unknown`), `BirthDate` (only for a complete, real calendar date; `null` for incomplete/unknown dates), `BirthYear` (when assertable), century via the checksum.

---

## 6) Examples (illustrative)

> **These are synthetic formats** to illustrate structure and checks; do **not** copy real identifiers.

- **RN, born 1994‑02‑13, male**: `940213 001 CC` → parity odd ⇒ male; compute `CC` with the ordinary rule.
- **RN, born 2006‑07‑05, female**: `060705 002 CC` → parity even ⇒ female; compute `CC` with the `2`-prefix rule.
- **RN, year known only**: `YY 00 00 XXX CC` — no birth date; `YY 00 02 XXX CC` is a later overflow value of the same family.
- **BIS, sex known, date 1985‑09‑30**: month `09 + 40 = 49` ⇒ `850930 XXX CC`.
- **BIS, sex unknown, month unknown (Art. 5)**: month field `20`, day `00`.

---

## 7) Implementation status

As of this revision the **.NET and TypeScript implementations conform to sections 2–6**: both pass the shared test vectors in `test-vectors/` (which cite the rule they exercise), and both agree — validity, the exact list of errors, birth year, birth date, BIS flag and sex — with an independent reference implementation written from this document on ~1.2 million generated inputs: ~970 000 11-digit numbers (year, every month field 00–75, every day 00–99, sequence numbers 000/001/002/287/288/997/998/999, both checksum variants) and ~250 000 hostile strings (wrong lengths, signs, separators, line breaks, non-ASCII and full-width digits).

Choices the sources do not settle (documented where used; all permissive, so a government-issued number is never rejected for them):
- the day part for month `00` (RN) and month field `20`/`40` (BIS) is accepted up to `99`;
- the check-digit variant of Art. 5/1 numbers (both accepted) and their sequence range (`000–999`);
- for `YY = 00`, month `00`, day `≥ 01` (RN) and `YY = 00` with a non-zero day part (BIS month field `20`/`40`) no birth year is exposed;
- 1800s births are reported as 1900s (2.1).

---

## 8) Official sources and verification status

Verification date: **2026-12-01**. “Read” = the document text was retrieved and read for this revision.

| Id | Source | Status |
|----|--------|--------|
| `[S1]` | **IBZ / Rijksregister — IT000 “Het identificatienummer”**, version **15.05.2016**. https://www.rijksregister.fgov.be/sites/default/files/documents/nl/rijksregister/onderrichtingen/IT-lijst/IT000_Rijksregisternummer.pdf (older host: `ibz.rrn.fgov.be`). Cites the KB of 3 April 1984 and the KB of 25 Nov 1997 (BS 16 Dec 1997) as legal basis for the RN composition. | **Read** (local copy `docs/IT000_Rijksregisternummer.pdf`). No newer version found. |
| `[S2]` | **IBZ / Rijksregister — IT101 “De geboortedatum”**, version **15.05.2016**. https://www.rijksregister.fgov.be/sites/default/files/documents/nl/rijksregister/onderrichtingen/IT-lijst/IT101_Geboortedatum.pdf | **Read.** |
| `[S3]` | **IBZ / Rijksregister — “Collecte de base / Basisverzameling”** (FR: `…/documents/fr/registre-national/instructions/liste-TI/Inst_Collecte_F.pdf`; NL: `…/IT-lijst/IST_Collecte_N.pdf`), file date 21 Oct 2024. Contains *“Toutes les positions doivent obligatoirement être remplies, éventuellement par des zéros.”* (NL: *“Alle vakken moeten worden ingevuld, eventueel met nullen.”*) | **Read.** Gives no rule on the *content* of a partial date. |
| `[S4]` | **KB of 8 February 1991** (BIS numbers). Original: Belgisch Staatsblad of 19 Feb 1991, numac 1991022467, pp. 3207–3208 (https://www.ejustice.just.fgov.be/eli/besluit/1991/02/08/1991022467/justel). Consolidated on the KSZ site: NL https://www.ksz-bcss.fgov.be/nl/page/koninklijk-besluit-van-8-februari-1991 · FR https://www.ksz-bcss.fgov.be/fr/page/arrete-royal-du-8-fevier-1991 | **Read** (gazette scan, Justel and KSZ text; Arts. 1–5, 6, 7 confirmed). Justel shows no amendment after the 2010 KB. The KSZ text does not yet include Art. 5/1. |
| `[S5]` | **KB of 13 October 1998** (BS 11 Nov 1998, numac 1998022655, in force 21 Nov 1998) amending the KB of 8 Feb 1991: Art. 1 adds the leading-`2` paragraph to Art. 4; Art. 2 replaces Art. 6 (no reuse); Art. 3 repeals Art. 7. Justel: https://www.ejustice.just.fgov.be/cgi_loi/change_lg.pl?language=nl&la=N&table_name=wet&cn=1998101338 | **Read.** |
| `[S6]` | **KSZ/BCSS — “Registries: concepten en regels”**, version **3.14 (05/05/2025)**, §4.1 “Het identificatienummer (INSZ)”. https://banquecarrefour.fgov.be/sites/default/files/assets/diensten_en_support/documentatie/tss_registries_concepts_nl.docx | **Read.** Most detailed source for day/month/sequence ranges. |
| `[S7]` | **KSZ/BCSS — “Rijksregister/KSZ-registers”**, section “Formaat van het INSZ”. NL: https://www.ksz-bcss.fgov.be/nl/project/rijksregisterksz-registers · FR: https://www.ksz-bcss.fgov.be/fr/project/registre-national-registres-bcss | **Read** (BAEC/DABS day > 31 statement confirmed). |
| `[S8]` | **KB of 22 June 2010** inserting Art. 5/1 into the KB of 8 Feb 1991 (BS 14 July 2010, numac 2010203741). Official: https://www.ejustice.just.fgov.be/cgi/article_body.pl?language=nl&caller=summary&pub_date=10-07-14&numac=2010203741 (gazette PDF: `/mopdf/2010/07/14_1.pdf`, p. 8). Non-official copy: https://etaamb.openjustice.be/nl/koninklijk-besluit-van-22-juni-2010_n2010203741.html | **Read** (Dutch and French official texts; Art. 5/1 §§1–2 confirmed). Official French: https://www.ejustice.just.fgov.be/cgi/article_body.pl?language=fr&caller=summary&pub_date=10-07-14&numac=2010203741 |
| `[S9]` | **KSZ/BCSS — “Handleiding Rijksregister en KSZ” (CBSS manual)**. https://banquecarrefour.fgov.be/sites/default/files/assets/diensten_en_support/cbss_manual_nl.pdf | **Read.** Contains a copy of the IT000/IT101 rules and the BIS creation procedure. Its printed examples `40 00 00 953 – 23` and `40 00 01 001 – 28` carry check digits that do **not** validate (valid: `81` and `33`, as in `[S1]`); treat those two numbers as typos. |
| `[S10]` | **RSZ/SocialSecurity — Dimona INSZ field**. https://www.socialsecurity.be/site/v2/dimona/nl/dimona/scenario/fields/action-insz | **Read.** Employer-oriented summary; no `+60`, no special dates. |
| `[S11]` | **KB of 3 April 1984** on the composition of the identification number of persons registered in the Rijksregister (BS 21 Apr 1984, numac 1984021129), as amended by the **KB of 25 Nov 1997** (BS 16 Dec 1997, numac 1997000892: restart of the sequence in 2000, leading `2`, Art. 7 repealed) and the **KB of 6 Nov 2007** (BS 11 Jan 2008, numac 2007000997, in force 21 Jan 2008: Arts. 1 and 5). Justel: https://www.ejustice.just.fgov.be/cgi_loi/change_lg.pl?language=nl&la=N&table_name=wet&cn=1984040333 (also `cn=1997112535`, `cn=2007110644`). | **Read** (Justel consolidated and amendment texts; the gazette scans were not viewed). Justel shows no amendment after 2008. |
| `[S12]` | **IBZ / Rijksregister — IT021** (fictitious numbers for children), version 30.11.2017: *“…gevolgd door 999-00 voor een jongen en door 000-00 voor een meisje.”* | **Read.** |
| `[S13]` | **eHealth — “RRConsult eH – Regels inzake goede businesspraktijken”**, v3.1 of 10/06/2022 (PDF): https://ehealth.fgov.be/ehealthplatform/file/cc73d96153bbd5448a56f19d925d05b1379c7f21/c1300a23b19332e0521274da89f411160c50a0c3/rrconsult_ws_ehealth-cot_business_regels_-_hosp_en_labo_v3.1_dd_100620221.pdf | **Read.** States the BIS month offsets +40/+20; no `+60`. |

*Replaced source:* the eHealth page `https://www.ehealth.fgov.be/nl/page/niss-insz`, cited in earlier revisions, returns **HTTP 404** (checked 2026-12-01). It is replaced by `[S13]`, which states the BIS month offsets, and by `[S7]` and `[S10]`.

**Not found / still needed to settle the open points**: any official statement on the largest day value issued for month `00` (the KSZ document gives the range `00–99`, not a value actually issued); which month values DABS-created numbers with a day above 31 carry; the sequence-number range and the check-digit variant for Art. 5/1 numbers. The original gazette scans of the 1984, 1997 and 2007 decrees were not viewed (the official Justel texts were read instead).

---

## 9) Notes and edge cases

- **No reuse of assigned numbers** (RN and BIS): IT000 (RN) and Art. 6 of the KB of 8 Feb 1991 as replaced in 1998 (BIS). `[S1]` `[S4]` `[S5]`
- **Errors are not corrected**: an error in sex or birth date makes the number unusable; the file is cancelled and re-collected. `[S1 p.3]`
- **BIS may not encode the true birth date or sex.** Expose BIS date/sex only as best-effort inferences. `[S4]` `[S6]`
- **Future dates**: no primary source sets a rule for the date part of a number relative to today; none is implemented.
- **Creation limits (not validity rules)**: the collection program accepts birth dates up to *“115 jaar vóór de dag van het opmaken van de collecte”* `[S3]`, and KSZ states *“De KSZ-datum ligt momenteel op 31/12/1926”* (no new KSZ-register person can be created with a birth date on or before it) `[S6]`. Both restrict how new numbers are created, not whether an existing number is valid.
- **Number errors**: a number based on a wrong birth date or sex must be destroyed (KB 1984 Art. 8 `[S11]`); a BIS number is **not** changed when its date or sex later proves wrong (KB 1991 Art. 9 `[S4]`).
- **Formatting**: machine exchange uses 11 digits; separators are for human-readable prints only. `[S6]` `[S10]`

---

*Prepared for the `Be.Identifiers.NationalNumber` package as a normative rule companion, with citations restricted to official Belgian government sources.*
