namespace VetNexus.DataAccess.Seed;

internal sealed partial class DemoDataBuilder
{
    private readonly List<AccountEntry> _debts = [];

    private void AddClinic()
    {
        Appointment A(Customer customer, RegisteredAnimal? animal, Veterinarian vet, int day, int hour, int minutes, string complaint,
            Urgency urgency = Urgency.Normal, bool field = false, AppointmentStatus status = AppointmentStatus.Planned) => new()
        {
            Customer = customer, Animal = animal, Veterinarian = vet, StartsAt = At(day, hour), EndsAt = At(day, hour).AddMinutes(minutes),
            Complaint = complaint, Urgency = urgency, IsFieldVisit = field, Status = status
        };
        var completed = new[]
        {
            A(_customers[5], _pets[0], _mehmet, -6, 10, 30, "Sağ ön ayakta topallama", status: AppointmentStatus.Completed),
            A(_customers[7], _pets[3], _mehmet, -3, 14, 30, "Kulak kaşıntısı ve kötü koku", status: AppointmentStatus.Completed),
            A(_customers[0], _cattle[3], _ayse, -2, 9, 60, "Süt veriminde düşme, iştahsızlık", Urgency.Today, true, AppointmentStatus.Completed),
        };
        db.AddRange(completed);
        db.AddRange(
            A(_customers[6], _pets[2], _mehmet, 0, 9, 30, "İlk karma aşı ve genel kontrol"),
            A(_customers[8], _pets[5], _can, 0, 11, 30, "Kusma, halsizlik", Urgency.Today),
            A(_customers[2], _cattle[24], _ayse, 0, 14, 60, "Doğum sonrası kontrol", field: true),
            A(_customers[8], _pets[4], _mehmet, 1, 10, 30, "Diş taşı kontrolü"),
            A(_customers[1], null, _ayse, 2, 9, 120, "Sürü şap aşılaması", field: true),
            A(_customers[5], _pets[1], _mehmet, 3, 15, 30, "Yıllık aşı"));
        var cancelled = A(_customers[9], null, _can, 1, 16, 30, "Buzağı ishali");
        cancelled.Status = AppointmentStatus.Cancelled;
        cancelled.CancelReason = "Müşteri erteledi";
        db.Add(cancelled);

        (string Findings, string Diagnosis, decimal Temperature, decimal Fee)[] findings =
        [
            ("Palpasyonda karpal eklemde ağrı, kırık yok", "Yumuşak doku travması", 38.6m, 500),
            ("Dış kulak yolunda eritem ve koyu akıntı", "Otitis eksterna", 38.9m, 500),
            ("Rumen hareketleri yavaş, ketonüri pozitif", "Subklinik ketozis", 38.4m, 600),
        ];
        foreach (var (appointment, f) in completed.Zip(findings))
        {
            var examination = new Examination
            {
                Animal = appointment.Animal!, Veterinarian = appointment.Veterinarian, Appointment = appointment, Date = appointment.StartsAt,
                Complaint = appointment.Complaint, Findings = f.Findings, Diagnosis = f.Diagnosis, Temperature = f.Temperature
            };
            db.Add(examination);
            _debts.Add(Debt(appointment.Customer, f.Fee, appointment.StartsAt, $"Muayene - {appointment.Animal!.Identity}",
                SourceTypes.Examination, examination.Id, appointment.Veterinarian));
        }
    }

    private void AddTreatments()
    {
        void T(RegisteredAnimal animal, Customer customer, string key, string lot, string diagnosis, decimal dose, int days, int times,
            AdministrationRoute route, int startAgo, Veterinarian vet)
        {
            var item = _stock[key];
            var last = today.AddDays(-startAgo + days - 1);
            var w = item.WithdrawalPeriods.FirstOrDefault(p => p.Kind == animal.Kind);
            var milk = animal is Animal { Sex: Sex.Female } && w is { MilkDays: > 0 };
            var treatment = new Treatment
            {
                Animal = animal, StockItem = item, LotNo = lot, Diagnosis = diagnosis, Dose = dose, DoseUnit = item.Unit, Days = days,
                TimesPerDay = times, Route = route, Veterinarian = vet, StartsOn = today.AddDays(-startAgo),
                MilkWithdrawalEnd = milk ? last.AddDays(w!.MilkDays) : null,
                MeatWithdrawalEnd = w is { MeatDays: > 0 } ? last.AddDays(w.MeatDays) : null,
                EggWithdrawalEnd = w is { EggDays: > 0 } ? last.AddDays(w.EggDays) : null
            };
            db.Add(treatment);
            var total = treatment.TotalAmount;
            Move(_batches[lot], StockMovementType.Application, -total, At(-startAgo, 12), SourceTypes.Treatment, treatment.Id, "Tedavi");
            _debts.Add(Debt(customer, total * item.SalePrice, At(-startAgo, 12),
                $"{item.Name} × {total:0.##} {item.Unit.Text().ToLowerInvariant()}", SourceTypes.Treatment, treatment.Id, vet));
        }

        T(_cattle[1], _customers[0], "Oksi", "OXY-2701", "Bronkopnömoni", 40, 3, 1, AdministrationRoute.IM, 10, _ayse);
        T(_cattle[3], _customers[0], "Meloksikam", "MLX-2706", "Subklinik ketozis, destek", 15, 1, 1, AdministrationRoute.SC, 2, _ayse);
        T(_cattle[22], _customers[2], "Sefaleksin", "SEF-2703", "Klinik mastitis", 1, 3, 2, AdministrationRoute.Intramammary, 4, _ayse);
        T(_cattle[26], _customers[2], "PenStrep", "PST-2612", "Ayak çürüğü", 25, 3, 1, AdministrationRoute.IM, 33, _ayse);
        T(_pets[3], _customers[7], "AmoksiKlav", "AMX-2706", "Otitis eksterna", 1, 7, 2, AdministrationRoute.Oral, 3, _mehmet);
    }

    private void AddInpatients()
    {
        var surgeryDone = new Surgery
        {
            Animal = _pets[4], Veterinarian = _mehmet, Date = At(-8, 11), Type = SurgeryType.DentalScaling, AnaesthesiaMethod = "Genel (izofluran)",
            AsaClass = 2, DurationMinutes = 45, Status = SurgeryStatus.Completed, StartedAt = At(-8, 11), StartedByVeterinarian = _mehmet,
            DischargeNote = "Yumuşak mama, 7 gün"
        };
        var surgeryToday = new Surgery
        {
            Animal = _pets[5], Veterinarian = _mehmet, Date = At(0, 15), Type = SurgeryType.Neutering, AnaesthesiaMethod = "Genel (izofluran)", AsaClass = 1
        };
        db.AddRange(surgeryDone, surgeryToday);
        _debts.Add(Debt(_customers[8], 2500, At(-8, 12), "Operasyon - Diş taşı temizliği (Limon)", SourceTypes.Surgery, surgeryDone.Id, _mehmet));

        var active = new Hospitalization
        {
            Animal = _pets[3], Veterinarian = _mehmet, AdmittedAt = At(-1, 16), CageNo = "K-3",
            Notes = [new() { Date = At(-1, 20), Note = "Sıvı tedavisi başlandı, genel durum stabil", Temperature = 38.7m, GivenMedicines = "Ringer laktat 500 ml", Veterinarian = _mehmet }]
        };
        var discharged = new Hospitalization { Animal = _pets[4], Veterinarian = _mehmet, AdmittedAt = At(-8, 13), DischargedAt = At(-7, 10), CageNo = "K-1" };
        db.AddRange(active, discharged);
        _debts.Add(Debt(_customers[8], 300, At(-7, 10), "Yatış ücreti - Limon (1 gün)", SourceTypes.Hospitalization, discharged.Id, _mehmet));
    }

    private void AddReproduction()
    {
        var bozkir = _batches["BZK-01"];
        var atlas = _batches["ATL-01"];

        ReproductionRecord Inseminate(Cattle cow, StockBatch batch, int daysAgo, int order)
        {
            var record = new ReproductionRecord
            {
                Animal = cow, Veterinarian = _ayse, Event = ReproductionEventType.Insemination, Date = today.AddDays(-daysAgo),
                Method = InseminationMethod.Artificial, Bull = batch.StockItem.Bull, StockBatch = batch, SemenInfo = batch.StockItem.Bull!.Name,
                EstrusAt = At(-daysAgo, 0), EstrusDetection = EstrusDetectionMethod.Observation, InseminatedAt = At(-daysAgo, 10), InseminationOrder = order
            };
            db.Add(record);
            Move(batch, StockMovementType.Application, -1, At(-daysAgo, 10), SourceTypes.Insemination, record.Id, "Tohumlama");
            var customer = cow.Farm!.Customer;
            _debts.Add(Debt(customer, 400, At(-daysAgo, 10), $"Tohumlama hizmeti - {cow.Identity}", SourceTypes.InseminationService, record.Id, _ayse));
            _debts.Add(Debt(customer, 350, At(-daysAgo, 10), $"Sperma - {cow.Identity}", SourceTypes.InseminationSemen, record.Id, _ayse));
            return record;
        }

        void Check(Cattle cow, ReproductionRecord insemination, int daysAgo, PregnancyResult result)
        {
            db.Add(new ReproductionRecord
            {
                Animal = cow, Veterinarian = _ayse, Event = ReproductionEventType.PregnancyCheck, Date = today.AddDays(-daysAgo),
                Result = result, RelatedInsemination = insemination
            });
            cow.ReproductiveStatus = result == PregnancyResult.Pregnant ? ReproductiveStatus.Pregnant : ReproductiveStatus.Open;
            cow.ExpectedBirthDate = result == PregnancyResult.Pregnant ? insemination.Date.AddDays(283) : null;
        }

        // Yakında doğuracak, kuruya ayrılacak, muayenesi gelmiş ve tekrarlayan inekler
        var nearBirth = _cattle[5];
        Check(nearBirth, Inseminate(nearBirth, bozkir, 278, 1), 240, PregnancyResult.Pregnant);
        nearBirth.ReproductiveStatus = ReproductiveStatus.Dry;
        var toDry = _cattle[6];
        Check(toDry, Inseminate(toDry, atlas, 221, 1), 180, PregnancyResult.Pregnant);
        var toCheck = _cattle[7];
        Inseminate(toCheck, bozkir, 33, 1);
        toCheck.ReproductiveStatus = ReproductiveStatus.Inseminated;
        var repeater = _cattle[8];
        Check(repeater, Inseminate(repeater, bozkir, 110, 1), 80, PregnancyResult.Open);
        Check(repeater, Inseminate(repeater, atlas, 75, 2), 45, PregnancyResult.Open);
        Check(repeater, Inseminate(repeater, bozkir, 40, 3), 6, PregnancyResult.Open);

        var birth = _cattle[23];
        db.Add(new ReproductionRecord
        {
            Animal = birth, Veterinarian = _ayse, Event = ReproductionEventType.Birth, Date = today.AddDays(-20),
            BirthEase = BirthEase.Easy, OffspringCount = 1
        });
        birth.ReproductiveStatus = ReproductiveStatus.Postpartum;

        var ovsynch = new SyncProtocol
        {
            Name = "Ovsynch (örnek)", Description = "Örnektir: ilaç, doz ve günler prospektüse ve hekim kararına göre düzenlenmelidir.",
            Steps =
            [
                new() { Order = 1, Day = 0, Description = "GnRH", StockItem = _stock["GnRH"], Dose = 2 },
                new() { Order = 2, Day = 7, Description = "PGF2α", StockItem = _stock["PGF"], Dose = 2 },
                new() { Order = 3, Day = 9, Description = "GnRH", StockItem = _stock["GnRH"], Dose = 2 },
                new() { Order = 4, Day = 10, Description = "Sabit zamanlı tohumlama (2. GnRH'den 16-20 saat sonra)", IsInsemination = true },
            ]
        };
        db.Add(ovsynch);

        // Süt ölçümleri: biri belirgin verim düşüşü gösterir.
        foreach (var (cow, i) in new[] { _cattle[2], _cattle[3], _cattle[10] }.Select((c, i) => (c, i)))
        {
            for (var day = 14; day >= 1; day--)
            {
                var litres = 24m + i * 2 + _random.Next(-10, 11) / 10m;
                if (i == 1 && day <= 7) litres *= 0.7m;
                db.Add(new MilkMeasurement { Animal = cow, Date = today.AddDays(-day), Litres = Math.Round(litres, 1) });
            }
        }
    }

    private void AddLaboratory()
    {
        void Antibiogram(RegisteredAnimal animal, int daysAgo, SampleType sample, string pathogen, params (string Name, SusceptibilityResult Result)[] rows) =>
            db.Add(new TestResult
            {
                Animal = animal, Veterinarian = _ayse, Date = At(-daysAgo, 13), Type = TestType.Antibiogram, SampleType = sample, Pathogen = pathogen,
                Summary = $"{pathogen}: {rows.Count(r => r.Result == SusceptibilityResult.Resistant)} dirençli / {rows.Length} antibiyotik", IsPositive = true,
                Susceptibilities = rows.Select(r => new AntibioticSusceptibility { Antibiotic = r.Name, Result = r.Result }).ToList()
            });

        const SusceptibilityResult s = SusceptibilityResult.Susceptible, r = SusceptibilityResult.Resistant, m = SusceptibilityResult.Intermediate;
        for (var i = 0; i < 6; i++)
            Antibiogram(_cattle[i], 20 + i * 25, SampleType.Milk, "Staphylococcus aureus", ("Oksitetrasiklin", i < 4 ? r : s),
                ("Penisilin", i < 3 ? r : m), ("Enrofloksasin", s), ("Sefaleksin", i == 0 ? r : s));
        for (var i = 0; i < 4; i++)
            Antibiogram(_cattle[21 + i], 15 + i * 30, SampleType.Feces, "Escherichia coli", ("Oksitetrasiklin", i < 3 ? r : s),
                ("Enrofloksasin", i == 0 ? r : s), ("Amoksisilin", i < 2 ? r : m));

        var panel = db.Set<LabPanel>().Local.First(p => p.Type == PanelType.Biochemistry);
        LabValue V(string code, AnimalKind kind, decimal value)
        {
            var p = panel.Parameters.First(x => x.Code == code);
            var range = p.ReferenceRanges.First(x => x.Kind == kind && x.AgeGroup is null);
            return new LabValue
            {
                Code = code, ParameterName = p.Name, Unit = p.Unit, Decimals = p.Decimals, Value = value, RefLow = range.Low, RefHigh = range.High,
                CriticalLow = range.CriticalLow, CriticalHigh = range.CriticalHigh,
                Flag = value >= range.CriticalHigh ? LabFlag.CriticalHigh : value <= range.CriticalLow ? LabFlag.CriticalLow
                    : value > range.High ? LabFlag.High : value < range.Low ? LabFlag.Low : LabFlag.Normal
            };
        }

        db.AddRange(
            new TestResult
            {
                Animal = _cattle[3], Veterinarian = _ayse, Date = At(-2, 11), Type = TestType.Biochemistry, Panel = panel, SampleType = SampleType.Serum,
                Source = LabSource.InHouseDevice, Summary = "BHB yüksek", CollectedAt = At(-2, 10), SampleNo = $"N-{today.AddDays(-2):yyMMdd}-0001",
                Values = [V("BHB", AnimalKind.Cattle, 1.9m), V("GLU", AnimalKind.Cattle, 41m), V("CA", AnimalKind.Cattle, 2.1m)]
            },
            new TestResult
            {
                Animal = _pets[3], Veterinarian = _mehmet, Date = At(-1, 17), Type = TestType.Biochemistry, Panel = panel, SampleType = SampleType.Serum,
                Source = LabSource.InHouseDevice, Summary = "Kreatinin kritik yüksek", CollectedAt = At(-1, 16), SampleNo = $"N-{today.AddDays(-1):yyMMdd}-0001",
                Values = [V("CREA", AnimalKind.Dog, 5.4m), V("BUN", AnimalKind.Dog, 68m), V("ALT", AnimalKind.Dog, 61m)]
            });
        db.Add(new DeviceProfile
        {
            Name = "Hemogram cihazı (örnek)", DeviceName = "VetScan HM5", SampleNoColumn = "Sample ID", PatientColumn = "Patient", DateColumn = "Date",
            Mappings = new[] { "WBC", "RBC", "HGB", "HCT", "MCV", "PLT" }.Select(c => new DeviceColumnMapping { Column = c, ParameterCode = c }).ToList()
        });
    }

    private void AddFinance()
    {
        // Geçmişten kalan, bir kısmı vadesi geçmiş borçlar
        _debts.Add(Debt(_customers[0], 4800, At(-75, 10), "Sürü şap aşılaması", null, null, _ayse));
        _debts.Add(Debt(_customers[1], 3600, At(-50, 10), "Koyun iç parazit uygulaması", null, null, _ayse));
        _debts.Add(Debt(_customers[9], 1450, At(-100, 10), "Buzağı tedavisi", null, null, _can));

        void Pay(Customer customer, decimal amount, PaymentMethod method, int day, int hour, int? chequeDueIn = null)
        {
            var entry = new AccountEntry
            {
                Customer = customer, Date = At(day, hour), Type = EntryType.Payment, Amount = amount, PaymentMethod = method,
                Description = $"Tahsilat ({method.Text()})", ReceiptNo = ++_receiptNo, CollectedByUser = _secretary
            };
            db.Add(entry);
            var left = amount;
            foreach (var debt in _debts.Where(d => d.Customer == customer && d.Date <= entry.Date).OrderBy(d => d.DueDate).ThenBy(d => d.Date))
            {
                var used = db.Set<PaymentAllocation>().Local.Where(a => a.DebtEntry == debt).Sum(a => a.Amount);
                var part = Math.Min(left, debt.Amount - used);
                if (part <= 0) continue;
                db.Add(new PaymentAllocation { PaymentEntry = entry, DebtEntry = debt, Amount = part });
                left -= part;
            }

            if (chequeDueIn is { } due)
                db.Add(new ChequeNote
                {
                    PaymentEntry = entry, Customer = customer, Type = method, Amount = amount, DueDate = today.AddDays(due),
                    BankOrDebtor = "Ziraat Bankası Elazığ Şubesi", SerialNo = $"CK-{700100 + _receiptNo}"
                });
        }

        Pay(_customers[1], 2000, PaymentMethod.Transfer, -30, 11);
        Pay(_customers[0], 3000, PaymentMethod.Cheque, -12, 15, 5);
        Pay(_customers[5], 500, PaymentMethod.Cash, -6, 11);
        Pay(_customers[8], 1500, PaymentMethod.Card, -7, 11);
        Pay(_customers[2], 500, PaymentMethod.Cash, 0, 9);

        Expense X(ExpenseCategory category, decimal amount, int ago, string text, PaymentMethod method, string? no = null) => new()
            { Category = category, Amount = amount, Date = today.AddDays(-ago), Description = text, PaymentMethod = method, DocumentNo = no };
        db.AddRange(X(ExpenseCategory.Medicine, 12600, 20, "Vetal aşı alımı", PaymentMethod.Transfer, "FTR-2026-118"),
            X(ExpenseCategory.Fuel, 1850, 5, "Saha aracı yakıt", PaymentMethod.Card), X(ExpenseCategory.Rent, 18000, 18, "Klinik kirası", PaymentMethod.Transfer),
            X(ExpenseCategory.Other, 320, 0, "Kargo ve temizlik malzemesi", PaymentMethod.Cash));
    }

    private void AddMessages()
    {
        db.AddRange(
            new OutgoingMessage
            {
                Customer = _customers[5], Channel = MessageChannel.WhatsApp, Recipient = _customers[5].Phone, Status = MessageStatus.Sent,
                Text = $"Sayın Ahmet Yılmaz, Karabaş için Kuduz Aşısı Yıllık (Köpek) {today.AddDays(7):dd.MM.yyyy} tarihinde yapılmalıdır. Randevu için bizi arayabilirsiniz. VetNexus Veteriner Kliniği",
                TemplateType = MessageTemplateType.VaccineReminder, Date = At(-1, 9), SentAt = At(-1, 9, 1)
            },
            new OutgoingMessage
            {
                Customer = _customers[9], Channel = MessageChannel.Sms, Recipient = _customers[9].Phone, Status = MessageStatus.NoConsent,
                Text = "Sayın Hasan Öztürk, vadesi geçmiş 1.450,00 TL borcunuz bulunmaktadır. Bilginize sunar, iyi günler dileriz. VetNexus Veteriner Kliniği",
                TemplateType = MessageTemplateType.DebtReminder, Date = At(-1, 9), FailureReason = "Müşterinin SMS izni yok"
            });
    }
}
