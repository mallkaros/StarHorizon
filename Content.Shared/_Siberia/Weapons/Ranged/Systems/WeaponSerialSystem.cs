using System.Text;
using Content.Shared.Examine;
using Content.Shared._Siberia.Weapons.Ranged.Components;
using Robust.Shared.Network;
using Robust.Shared.Random;

namespace Content.Shared._Siberia.Weapons.Ranged.Systems;

public sealed class WeaponSerialSystem : EntitySystem
{
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly INetManager _net = default!;

    // алфавит. На будущее можно будет добавить # или любой другой символ который не буква и не цифра
    // чтобы сделать систему спиливания серийного номера, хотя кому это надо...
    // а вообще можно будет реализовать систему добавления серийного номера как отпечатки но на гильзы.
    // потому что в реальности каждое оружие оставляет уникальные насечки на стрелянной гильзе.
    // то бишь ДШНФ смогут "снять" эти насечки с гильзы но с искажением в виде замены большинства символов на #.
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<WeaponSerialComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<WeaponSerialComponent, ExaminedEvent>(OnExamined);
    }

    // генерирует серийный номер для всего оружия что появляется в мире, а не только на то, что есть раундстартом.
    private void OnMapInit(EntityUid uid, WeaponSerialComponent component, MapInitEvent args)
    {
        if (!_net.IsServer)
            return;

        if (!component.HasSerial)
        {
            component.SerialNumber = null;
            return;
        }

        if (string.IsNullOrEmpty(component.SerialNumber))
        {
            component.SerialNumber = GenerateSerialNumber(component.SerialType);
            Dirty(uid, component);
        }
    }

    // что видит игрок при осмотре оружия. Если в прототипе HasSerial=false то, напишет что серийный номер отсутствует.
    private void OnExamined(EntityUid uid, WeaponSerialComponent component, ExaminedEvent args)
    {
        if (!component.HasSerial || string.IsNullOrEmpty(component.SerialNumber))
        {
            args.PushMarkup(Loc.GetString("weapon-serial-examine-absent"));
            return;
        }

        args.PushMarkup(Loc.GetString("weapon-serial-examine",
            ("serial", component.SerialNumber)));
    }

    private string GenerateSerialNumber(WeaponSerialType type)
    {
        return type switch
        {
            WeaponSerialType.Energy => GenerateEnergySerial(),
            _ => GenerateFirearmSerial(),
        };
    }

    // генератор серийного номера для огнестрельного оружия.
    private string GenerateFirearmSerial()
    {
        // огнестрельное: AAAA-AAAA-AAAA
        var sb = new StringBuilder(14);
        for (var group = 0; group < 3; group++)
        {
            if (group > 0)
                sb.Append('-');

            for (var i = 0; i < 4; i++)
                sb.Append(Alphabet[_random.Next(Alphabet.Length)]);
        }
        return sb.ToString();
    }

    // генератор серийного номера для энергетического оружия.
    private string GenerateEnergySerial()
    {
        // энергетическое: ENR-AAA-AAA-AAA-AAA
        var sb = new StringBuilder(19);
        sb.Append("ENR-");
        for (var group = 0; group < 4; group++)
        {
            if (group > 0)
                sb.Append('-');

            for (var i = 0; i < 3; i++)
                sb.Append(Alphabet[_random.Next(Alphabet.Length)]);
        }
        return sb.ToString();
    }
}
