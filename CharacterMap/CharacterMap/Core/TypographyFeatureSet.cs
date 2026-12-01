using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Windows.UI.Xaml;

namespace CharacterMap.Core;

public sealed class TypographyParameterChoice
{
    public uint Value { get; }
    public string DisplayName { get; }

    public TypographyParameterChoice(uint value, string displayName)
    {
        Value = value;
        DisplayName = displayName;
    }

    public override string ToString() => DisplayName;
}

public sealed class TypographyExclusiveChoice
{
    public string DisplayName { get; }
    public string Tag { get; }
    public TypographyFeatureOption Option { get; }
    public bool IsDefault => Option is null;
    public Visibility TagVisibility => string.IsNullOrEmpty(Tag) ? Visibility.Collapsed : Visibility.Visible;

    public TypographyExclusiveChoice(string displayName, string tag, TypographyFeatureOption option)
    {
        DisplayName = displayName;
        Tag = tag;
        Option = option;
    }

    public override string ToString() => DisplayName;
}

public sealed partial class TypographyFeatureOption : ObservableObject
{
    private readonly Action _onChanged;
    private uint _value;
    private IReadOnlyList<TypographyParameterChoice> _parameterChoices;

    public DWriteTypographyFeatureName Feature { get; }
    public string Tag { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public OpenTypeFeatureDescriptor Descriptor { get; }
    public uint DefaultValue => Descriptor.IsDefaultOn ? 1u : 0u;
    public uint MaxValue { get; }
    public bool IsDefaultOn => Descriptor.IsDefaultOn;
    public bool IsInternal => Descriptor.IsInternal;
    public bool IsIndexed => MaxValue > 1;
    public bool IsToggle => !IsIndexed && Descriptor.ControlKind != TypographyControlKind.ExclusiveOption;

    public TypographyFeatureOption(TypographyFeatureInfo info, OpenTypeFeatureDescriptor descriptor, Action onChanged)
    {
        Feature = info.Feature;
        Tag = DirectWrite.GetTagName((uint)info.Feature);
        DisplayName = info.DisplayName;
        string desc = OpenTypeFeatureMetadata.GetFeatureDescription(info.Feature);
        Description = string.IsNullOrWhiteSpace(desc) ? null : desc;
        Descriptor = descriptor;
        MaxValue = info.MaxParameter > 1
            ? Math.Min(info.MaxParameter, 20u)
            : 1u;
        _onChanged = onChanged;
        _value = DefaultValue;
    }

    public uint Value
    {
        get => _value;
        set
        {
            uint clamped = value > MaxValue ? MaxValue : value;
            if (_value == clamped)
                return;

            _value = clamped;
            NotifyValueChanged();
            _onChanged?.Invoke();
        }
    }

    public bool IsEnabled
    {
        get => _value != 0;
        set => Value = value ? (_value > 0 ? _value : 1u) : 0u;
    }

    public bool IsModified => _value != DefaultValue;

    public IReadOnlyList<TypographyParameterChoice> ParameterChoices
    {
        get
        {
            if (_parameterChoices is null)
            {
                string defaultLabel = Localization.Get("OpenTypeDefaultOption");
                if (string.IsNullOrWhiteSpace(defaultLabel))
                    defaultLabel = "Default";

                List<TypographyParameterChoice> list = new((int)MaxValue + 1)
                {
                    new(0u, defaultLabel)
                };
                for (uint i = 1; i <= MaxValue; i++)
                    list.Add(new(i, i.ToString()));

                _parameterChoices = list;
            }
            return _parameterChoices;
        }
    }

    public TypographyParameterChoice SelectedParameterChoice
    {
        get
        {
            IReadOnlyList<TypographyParameterChoice> choices = ParameterChoices;
            int idx = (int)Math.Min(_value, (uint)(choices.Count - 1));
            return choices[idx];
        }
        set
        {
            if (value is not null)
                Value = value.Value;
        }
    }

    internal bool SetValueSilent(uint value)
    {
        uint clamped = value > MaxValue ? MaxValue : value;
        if (_value == clamped)
            return false;

        _value = clamped;
        NotifyValueChanged();
        return true;
    }

    private void NotifyValueChanged()
    {
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(IsEnabled));
        OnPropertyChanged(nameof(IsModified));
        if (IsIndexed)
            OnPropertyChanged(nameof(SelectedParameterChoice));
    }

    public TypographyFeatureInfo ToFeatureInfo()
        => new(Feature, parameter: _value);

    public DWriteTypographyFeature ToDWriteFeature()
        => new() { Name = Feature, Parameter = _value };
}

public sealed partial class TypographyFeatureGroupModel : ObservableObject
{
    private readonly Action _onChanged;
    private TypographyExclusiveChoice _selectedChoice;

    public TypographyFeatureGroupKind Kind { get; }
    public string Title { get; }
    public string Description { get; }
    public bool IsInternal => Kind == TypographyFeatureGroupKind.Internal;
    public Visibility DescriptionVisibility => string.IsNullOrEmpty(Description) ? Visibility.Collapsed : Visibility.Visible;
    public TypographyGroupSelectionMode SelectionMode { get; }
    public bool IsExclusive => SelectionMode == TypographyGroupSelectionMode.Exclusive;
    public IReadOnlyList<TypographyFeatureOption> Options { get; }
    public IReadOnlyList<TypographyExclusiveChoice> ExclusiveChoices { get; }

    public TypographyFeatureGroupModel(
        TypographyFeatureGroupKind kind,
        IReadOnlyList<TypographyFeatureOption> options,
        Action onChanged)
    {
        Kind = kind;
        Title = OpenTypeFeatureMetadata.GetGroupDisplayName(kind);
        Description = OpenTypeFeatureMetadata.GetGroupDescription(kind);
        SelectionMode = OpenTypeFeatureMetadata.GetGroupSelectionMode(kind);
        Options = options;
        _onChanged = onChanged;

        if (IsExclusive)
        {
            string defaultLabel = Localization.Get("OpenTypeDefaultOption");
            if (string.IsNullOrWhiteSpace(defaultLabel))
                defaultLabel = "Default";

            List<TypographyExclusiveChoice> choices = new(options.Count + 1)
            {
                new(defaultLabel, string.Empty, null)
            };
            foreach (TypographyFeatureOption opt in options)
                choices.Add(new(opt.DisplayName, opt.Tag, opt));

            ExclusiveChoices = choices;
            _selectedChoice = choices[0];
        }
        else
            ExclusiveChoices = [];
    }

    public TypographyExclusiveChoice SelectedChoice
    {
        get => _selectedChoice;
        set
        {
            if (!IsExclusive || value is null || ReferenceEquals(_selectedChoice, value))
                return;

            _selectedChoice = value;
            bool anyChanged = false;
            foreach (TypographyFeatureOption opt in Options)
            {
                uint target = ReferenceEquals(opt, value.Option) ? 1u : 0u;
                if (opt.SetValueSilent(target))
                    anyChanged = true;
            }

            OnPropertyChanged();
            if (anyChanged)
                _onChanged?.Invoke();
        }
    }

    internal void SyncExclusiveSelectionFromOptions()
    {
        if (!IsExclusive || ExclusiveChoices.Count == 0)
            return;

        TypographyExclusiveChoice active = ExclusiveChoices[0];
        foreach (TypographyExclusiveChoice choice in ExclusiveChoices)
        {
            if (choice.Option is { IsEnabled: true })
            {
                active = choice;
                break;
            }
        }

        if (!ReferenceEquals(_selectedChoice, active))
        {
            _selectedChoice = active;
            OnPropertyChanged(nameof(SelectedChoice));
        }
    }
}

public sealed partial class TypographyFeatureSet : ObservableObject
{
    public static TypographyFeatureSet Empty { get; } = new([]);

    private DWriteTypographyCollection _cachedCollection;
    private bool _suppressNotifications;

    public event EventHandler Changed;

    public IReadOnlyList<TypographyFeatureGroupModel> Groups { get; }
    public IReadOnlyList<TypographyFeatureOption> AllOptions { get; }
    public bool HasFeatures => AllOptions.Count > 0;
    public ICommand ResetCommand { get; }

    public bool HasCustomizations => ActiveCustomizationsCount > 0;
    public Visibility ResetButtonVisibility => HasCustomizations ? Visibility.Visible : Visibility.Collapsed;

    public int ActiveCustomizationsCount
    {
        get;
        private set
        {
            if (field == value)
                return;

            field = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasCustomizations));
            OnPropertyChanged(nameof(ResetButtonVisibility));
            OnPropertyChanged(nameof(SummaryText));
        }
    }

    public string SummaryText
    {
        get
        {
            if (ActiveCustomizationsCount == 0)
                return string.Empty;

            List<string> activeNames = [];
            foreach (TypographyFeatureOption opt in AllOptions)
            {
                if (opt.IsModified)
                    activeNames.Add(opt.ToFeatureInfo().DisplayName);
            }

            return string.Join(", ", activeNames);
        }
    }

    public bool RequiresNativeRender
    {
        get
        {
            foreach (TypographyFeatureOption opt in AllOptions)
            {
                if (!opt.IsModified)
                    continue;

                if (!opt.Descriptor.IsXamlSupported)
                    return true;

                if (opt.Value > 1 && !TypographySetter.IsXamlIndexedFeature(opt.Feature))
                    return true;
            }

            return false;
        }
    }

    private TypographyFeatureSet(IReadOnlyList<TypographyFeatureInfo> sourceFeatures)
    {
        ResetCommand = new RelayCommand(Reset);

        if (sourceFeatures is null || sourceFeatures.Count == 0)
        {
            Groups = [];
            AllOptions = [];
            return;
        }

        Dictionary<TypographyFeatureGroupKind, List<TypographyFeatureOption>> grouped = [];
        List<TypographyFeatureOption> allOptions = [];
        HashSet<DWriteTypographyFeatureName> seen = [];

        foreach (TypographyFeatureInfo info in sourceFeatures)
        {
            if (info is null || info.Feature == DWriteTypographyFeatureName.None)
                continue;

            if (!seen.Add(info.Feature))
                continue;

            OpenTypeFeatureDescriptor desc = OpenTypeFeatureMetadata.Get(info.Feature);
            if (desc.IsHidden)
                continue;

            TypographyFeatureOption option = new(info, desc, OnOptionChanged);
            allOptions.Add(option);

            if (!grouped.TryGetValue(desc.Group, out List<TypographyFeatureOption> bucket))
            {
                bucket = [];
                grouped[desc.Group] = bucket;
            }
            bucket.Add(option);
        }

        List<TypographyFeatureGroupModel> groups = [];
        foreach (KeyValuePair<TypographyFeatureGroupKind, List<TypographyFeatureOption>> kvp in grouped.OrderBy(k => OpenTypeFeatureMetadata.GetGroupOrder(k.Key)))
        {
            List<TypographyFeatureOption> ordered = kvp.Key is TypographyFeatureGroupKind.StylisticSets or TypographyFeatureGroupKind.CharacterVariants
                ? kvp.Value.OrderBy(o => o.Tag, StringComparer.Ordinal).ToList()
                : kvp.Value.OrderBy(o => o.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();

            groups.Add(new(kvp.Key, ordered, OnOptionChanged));
        }

        Groups = groups;
        AllOptions = allOptions;
    }

    public static TypographyFeatureSet Create(CMFontFace face, bool singleGlyphOnly = false)
    {
        if (face is null)
            return Empty;

        IReadOnlyList<TypographyFeatureInfo> raw = face.TypographyFeatures;
        if (raw is null || raw.Count == 0)
            return Empty;

        if (!singleGlyphOnly)
            return new(raw);

        List<TypographyFeatureInfo> filtered = [];
        foreach (TypographyFeatureInfo info in raw)
        {
            if (info is null || info.Feature == DWriteTypographyFeatureName.None)
                continue;

            OpenTypeFeatureDescriptor desc = OpenTypeFeatureMetadata.Get(info.Feature);
            if (!desc.IsHidden && !desc.RequiresTextRun)
                filtered.Add(info);
        }

        return filtered.Count > 0 ? new(filtered) : Empty;
    }

    public static TypographyFeatureSet Create(IReadOnlyList<TypographyFeatureInfo> features)
    {
        if (features is null || features.Count == 0)
            return Empty;

        return new(features);
    }

    public void Reset()
    {
        _suppressNotifications = true;
        bool changed = false;
        try
        {
            foreach (TypographyFeatureOption opt in AllOptions)
            {
                if (opt.SetValueSilent(opt.DefaultValue))
                    changed = true;
            }

            foreach (TypographyFeatureGroupModel group in Groups)
                group.SyncExclusiveSelectionFromOptions();
        }
        finally
        {
            _suppressNotifications = false;
        }

        if (changed)
            OnOptionChanged();
    }

    public void ApplyFrom(TypographyFeatureSet other)
    {
        if (other is null || AllOptions.Count == 0)
            return;

        Dictionary<DWriteTypographyFeatureName, uint> map = [];
        foreach (TypographyFeatureOption opt in other.AllOptions)
        {
            if (opt.IsModified)
                map[opt.Feature] = opt.Value;
        }

        ApplyMap(map);
    }

    public void ApplyFrom(IReadOnlyList<TypographyFeatureInfo> features)
    {
        if (AllOptions.Count == 0)
            return;

        Dictionary<DWriteTypographyFeatureName, uint> map = [];
        if (features is not null)
        {
            foreach (TypographyFeatureInfo f in features)
            {
                if (f is not null && f.Feature != DWriteTypographyFeatureName.None)
                    map[f.Feature] = f.Parameter;
            }
        }

        ApplyMap(map);
    }

    private void ApplyMap(Dictionary<DWriteTypographyFeatureName, uint> map)
    {
        _suppressNotifications = true;
        bool changed = false;
        try
        {
            foreach (TypographyFeatureOption opt in AllOptions)
            {
                uint target = map.TryGetValue(opt.Feature, out uint val) ? val : opt.DefaultValue;
                if (opt.SetValueSilent(target))
                    changed = true;
            }

            foreach (TypographyFeatureGroupModel group in Groups)
                group.SyncExclusiveSelectionFromOptions();
        }
        finally
        {
            _suppressNotifications = false;
        }

        if (changed)
            OnOptionChanged();
    }

    public IReadOnlyList<DWriteTypographyFeature> GetEffectiveFeatures()
    {
        if (ActiveCustomizationsCount == 0)
            return [];

        List<DWriteTypographyFeature> list = new(ActiveCustomizationsCount);
        foreach (TypographyFeatureOption opt in AllOptions)
        {
            if (opt.IsModified)
                list.Add(opt.ToDWriteFeature());
        }
        return list;
    }

    public List<TypographyFeatureInfo> ToFeatureInfoList()
    {
        if (ActiveCustomizationsCount == 0)
            return [TypographyFeatureInfo.None];

        List<TypographyFeatureInfo> list = new(ActiveCustomizationsCount);
        foreach (TypographyFeatureOption opt in AllOptions)
        {
            if (opt.IsModified)
                list.Add(opt.ToFeatureInfo());
        }
        return list;
    }

    public DWriteTypographyCollection ToDWriteCollection()
    {
        if (_cachedCollection is null)
        {
            DWriteTypographyCollection col = new();
            foreach (TypographyFeatureOption opt in AllOptions)
            {
                if (opt.IsModified)
                    col.AddFeature(opt.Feature, opt.Value);
            }
            _cachedCollection = col;
        }
        return _cachedCollection;
    }

    private void OnOptionChanged()
    {
        if (_suppressNotifications)
            return;

        _cachedCollection = null;
        int count = 0;
        foreach (TypographyFeatureOption opt in AllOptions)
        {
            if (opt.IsModified)
                count++;
        }

        ActiveCustomizationsCount = count;
        OnPropertyChanged(nameof(SummaryText));
        OnPropertyChanged(nameof(RequiresNativeRender));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
