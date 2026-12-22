using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace CurrentDataProcessing.Models
{
    [XmlRoot("CorrectionProfiles")]
    public class CorrectionProfileDocument
    {
        public List<CorrectionProfile> Profiles { get; set; } = new List<CorrectionProfile>();
        public string SelectedProfileName { get; set; }
        public string EditorSelectedProfileName { get; set; }
    }

    public sealed class CorrectionProfileStore
    {
        private const string InitialProfileName = "原始数据";
        private readonly string _filePath;

        public CorrectionProfileStore()
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "CurrentDataProcessing");
            _filePath = Path.Combine(folder, "correction-profiles.xml");
        }

        public CorrectionProfileDocument Load(CorrectionProfile defaultProfile)
        {
            if (defaultProfile == null) throw new ArgumentNullException(nameof(defaultProfile));
            if (!File.Exists(_filePath) || new FileInfo(_filePath).Length == 0)
                return CreateInitialDocument(defaultProfile);

            var serializer = new XmlSerializer(typeof(CorrectionProfileDocument));
            CorrectionProfileDocument document;
            try
            {
                using (var stream = File.OpenRead(_filePath))
                    document = serializer.Deserialize(stream) as CorrectionProfileDocument;
            }
            catch (InvalidOperationException)
            {
                return CreateInitialDocument(defaultProfile);
            }

            if (document == null || document.Profiles == null || document.Profiles.Count == 0)
                return CreateInitialDocument(defaultProfile);
            if (document.Profiles.Any(profile => profile == null || string.IsNullOrWhiteSpace(profile.Name)) ||
                document.Profiles.Select(profile => profile.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase).Count() != document.Profiles.Count)
                return CreateInitialDocument(defaultProfile);
            if (document.Profiles.Any(profile =>
                    !IsFinite(profile.Channel1Multiplier) || !IsFinite(profile.Channel1Offset) ||
                    !IsFinite(profile.Channel2Multiplier) || !IsFinite(profile.Channel2Offset) ||
                    !IsFinite(profile.Channel3Multiplier) || !IsFinite(profile.Channel3Offset) ||
                    !IsFinite(profile.Channel4Multiplier) || !IsFinite(profile.Channel4Offset)))
                return CreateInitialDocument(defaultProfile);

            return document;
        }

        public void Save(
            IList<CorrectionProfile> profiles,
            string selectedProfileName,
            string editorSelectedProfileName)
        {
            if (profiles == null) throw new ArgumentNullException(nameof(profiles));
            var folder = Path.GetDirectoryName(_filePath);
            Directory.CreateDirectory(folder);

            var document = new CorrectionProfileDocument
            {
                Profiles = new List<CorrectionProfile>(),
                SelectedProfileName = selectedProfileName,
                EditorSelectedProfileName = editorSelectedProfileName
            };
            foreach (var profile in profiles)
                document.Profiles.Add(profile.Clone());

            var serializer = new XmlSerializer(typeof(CorrectionProfileDocument));
            using (var stream = File.Create(_filePath))
                serializer.Serialize(stream, document);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private CorrectionProfileDocument CreateInitialDocument(CorrectionProfile defaultProfile)
        {
            var profile = defaultProfile.Clone();
            profile.Name = InitialProfileName;
            var document = new CorrectionProfileDocument
            {
                Profiles = new List<CorrectionProfile> { profile },
                SelectedProfileName = profile.Name,
                EditorSelectedProfileName = profile.Name
            };
            Save(document.Profiles, profile.Name, profile.Name);
            return document;
        }
    }
}
