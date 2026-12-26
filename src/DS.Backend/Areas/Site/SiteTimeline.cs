using DS.Backend.Areas.Site.Models;
using DS.Domain.DTOs;

namespace DS.Backend.Areas.Site
{
    public record SitePhase(string Title, string Path, bool IsOpen, DateOnly? Opens, DateOnly? Closes)
    {
        public string Name { get; init; }
        public string Action { get; init; }
        public string AlsoAction { get; init; }
        public string Preparation { get; init; }
        public string PreparationLink { get; init; }
        public string Audience { get; init; }
        public string[] Tasks { get; init; } = [];
        public string Note { get; init; }
    }

    public record SiteStop(string Title, string Text, string Path = null, string State = "", string Status = "");

    public record SiteNextStep(string Title, string Text, string LinkText, string Href);

    public class SiteTimeline
    {
        private const int DaysWithoutClosingDate = 30;

        public SitePhase PreSignup { get; private init; }
        public SitePhase Signup { get; private init; }
        public SitePhase WishRound { get; private init; }
        public SitePhase ActivitySignup { get; private init; }
        public DateOnly? PaymentDueOn { get; private init; }
        public CampDatesViewModel Camp { get; private init; }
        public DateOnly Today { get; private init; }
        public bool HasProgram { get; private init; }
        public List<SitePhase> Phases => [PreSignup, Signup, WishRound, ActivitySignup];

        public static SiteTimeline Create(RegistrationSettingsDto settings, RegistrationDatesDto dates, List<CampDayDto> campDays, DateOnly today, bool hasProgram)
        {
            settings ??= new RegistrationSettingsDto();
            dates ??= new RegistrationDatesDto();

            return new SiteTimeline
            {
                PreSignup = new SitePhase("Forhånds\u00adtilmelding", "tilmelding", settings.IsPreSignupOpen == true, dates.PreSignupOpensOn, dates.PreSignupClosesOn)
                {
                    Name = "Forhåndstilmeldingen",
                    Action = "Meld gruppen til",
                    AlsoAction = "melde gruppen til",
                    Preparation = "Find gruppenummeret og gruppens oplysninger frem.",
                    PreparationLink = "Se, hvordan I gør",
                    Audience = "For gruppen. Én leder melder gruppen til.",
                    Tasks = ["Angiv gruppenummer", "Indtast gruppens oplysninger", "Opret bruger"],
                    Note = "Når gruppen er oprettet, kan I invitere flere ledere, så enhederne selv kan stå for resten."
                },
                Signup = new SitePhase("Endelig tilmelding", "tilmelding", settings.IsSignupOpen == true, dates.SignupOpensOn, dates.SignupClosesOn)
                {
                    Name = "Den endelige tilmelding",
                    Action = "Opret spejdere og patruljer",
                    AlsoAction = "oprette spejdere og patruljer",
                    Preparation = "Saml navne og dage på de spejdere, der skal med.",
                    PreparationLink = "Se, hvordan I gør",
                    Audience = "For lederne i hver enhed.",
                    Tasks = ["Log ind på HQ", "Opret spejdere og patruljer", "Vælg hel eller halv uge for hver spejder", "Fordel spejderne i patruljer"],
                    Note = "Vi bruger kun spejdernes alder og køn til ansøgninger hos korpset. Navnet bruges kun til at kende spejderen."
                },
                WishRound = new SitePhase("Ønske\u00adrunde", "aktivitetskatalog", settings.IsActivityWishRoundOpen == true, dates.ActivityWishRoundOpensOn, dates.ActivityWishRoundClosesOn)
                {
                    Name = "Ønskerunden",
                    Action = "Meld patruljernes ønsker ind",
                    AlsoAction = "melde patruljernes ønsker ind",
                    Preparation = "Kig kataloget igennem med patruljerne.",
                    PreparationLink = "Se aktivitetskataloget",
                    Audience = "Spejderne vælger, lederen melder ønskerne ind.",
                    Tasks = ["Spejderne kigger i aktivitetskataloget", "Lederen logger ind", "Lederen melder ønsker ind"],
                    Note = "Når ønskerunden er lukket, fordeler vi aktiviteterne ud fra ønskerne. I kan se jeres aktiviteter på HQ."
                },
                ActivitySignup = new SitePhase("Aktivitets\u00adtilmelding", "aktivitetskatalog", settings.IsActivitySignupOpen == true, dates.ActivitySignupOpensOn, dates.ActivitySignupClosesOn)
                {
                    Name = "Aktivitetstilmeldingen",
                    Action = "Tilmeld patruljerne til aktiviteter",
                    AlsoAction = "tilmelde patruljerne til aktiviteter",
                    Preparation = "Kig kataloget igennem med patruljerne.",
                    PreparationLink = "Se aktivitetskataloget",
                    Audience = "Først til mølle på de pladser, der er tilbage.",
                    Tasks = ["Lederen logger ind igen", "Tilmelder til ledige pladser"],
                    Note = "Ønskerne er fordelt, før tilmeldingen åbner."
                },
                PaymentDueOn = dates.PaymentDueOn,
                Camp = CampDatesViewModel.From(campDays),
                Today = today,
                HasProgram = hasProgram
            };
        }

        public SiteStop StopFor(SitePhase phase)
        {
            var state = phase.IsOpen ? "åben" : phase == NextPhase() && !Phases.Any(other => other.IsOpen) ? "næste" : "";
            var status = state switch
            {
                "åben" => "Åben nu",
                "næste" => "Næste stop",
                _ => ""
            };

            return new SiteStop(phase.Title, SiteFormat.Period(phase.Opens, phase.Closes), phase.Path, state, status);
        }

        public SiteStop PaymentStop()
        {
            return new SiteStop("Betaling", PaymentDueOn == null ? SiteFormat.NotSet : "Senest " + SiteFormat.LongDate(PaymentDueOn), "priser-og-betaling");
        }

        public List<SiteStop> CampStops()
        {
            var stops = new List<SiteStop> { new("Ankomst", SiteFormat.LongDate(Camp.Arrival), State: "lejr") };
            stops.AddRange(Camp.ChangeDays.Select(day => new SiteStop("Skiftedag", SiteFormat.LongDate(day), State: "lejr")));
            stops.Add(new SiteStop("Afrejse", SiteFormat.LongDate(Camp.Departure), State: "lejr"));

            return stops;
        }

        public SiteNextStep NextStep(string hqUrl)
        {
            if (Camp.Departure < Today) return new SiteNextStep("Tak for en god lejr", "Læs, hvad der skete i byen.", "Nyt fra lejren", "/nyt");

            if (Camp.Arrival <= Today && HasProgram) return new SiteNextStep("Velkommen til lejren", "Se, hvad der sker i dag.", "Se programmet", "/" + SiteNavigation.ProgramPath);

            if (Camp.Arrival <= Today) return new SiteNextStep("Velkommen til lejren", "Find det praktiske om dagene i Tydal.", "Se praktisk info", "/" + SiteNavigation.PracticalInfoPath);

            var open = Phases.Where(phase => phase.IsOpen).OrderBy(phase => phase.Closes ?? DateOnly.MaxValue).ToList();
            if (open.Count > 0) return new SiteNextStep(open[0].Action, OpenText(open), "Åbn DS28 HQ", hqUrl);

            var next = NextPhase();
            if (next == null) return new SiteNextStep("Gør gruppen klar til lejren", "Se datoer, priser og transport.", "Se praktisk info", "/" + SiteNavigation.PracticalInfoPath);

            var opening = next.Opens > Today ? $"{next.Name} åbner {SiteFormat.LongDate(next.Opens)}" : $"{next.Name} åbner snart";

            return new SiteNextStep(opening, next.Preparation, next.PreparationLink, "/" + next.Path);
        }

        public (string Number, string Text)? Countdown()
        {
            if (Camp.Arrival is not DateOnly arrival || Camp.Departure is not DateOnly departure) return null;

            var days = arrival.DayNumber - Today.DayNumber;
            if (days > 1) return (days.ToString(), "dage til vi rider ud");

            if (days == 1) return ("1", "dag til vi rider ud");

            if (days == 0) return ("I dag", "rider vi ud");

            if (Today <= departure) return ($"Dag {1 - days}", $"af {departure.DayNumber - arrival.DayNumber + 1} på prærien");

            return ("Tak", "for en god lejr");
        }

        private SitePhase NextPhase()
        {
            return Phases.FirstOrDefault(phase => !phase.IsOpen
                && phase.Opens is DateOnly opens
                && Today <= (phase.Closes ?? opens.AddDays(DaysWithoutClosingDate)));
        }

        private string OpenText(List<SitePhase> open)
        {
            var text = $"{open[0].Name} er åben.";
            if (open[0].Closes is DateOnly closes)
            {
                text += $" Frist {SiteFormat.LongDate(closes)}" + (closes.DayNumber - Today.DayNumber) switch
                {
                    > 1 and var days => $", om {days} dage.",
                    1 => ", i morgen.",
                    0 => ", i dag.",
                    _ => "."
                };
            }

            if (open.Count > 1) text += $" I kan også {string.Join(" og ", open.Skip(1).Select(phase => phase.AlsoAction))}.";

            return text;
        }
    }
}
