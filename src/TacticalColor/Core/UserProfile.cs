using System;
using System.Text.Json.Serialization;

namespace TacticalColor.Core
{
    /// <summary>
    /// Profil local de l'utilisateur : un pseudo et une photo, enregistrés sur sa machine.
    /// Aucune donnée ne part ailleurs : il n'y a ni compte ni serveur.
    /// </summary>
    public sealed class UserProfile : ObservableObject
    {
        public event Action? Changed;

        string _name = "";
        int _avatarVersion;

        public UserProfile() { PropertyChanged += (_, _) => Changed?.Invoke(); }

        /// <summary>Pseudo affiché. Vide = pas encore choisi.</summary>
        public string Name
        {
            get => _name;
            set
            {
                var v = (value ?? "").Trim();
                if (v.Length > 24) v = v.Substring(0, 24);
                if (Set(ref _name, v)) Raise(nameof(Initial));
            }
        }

        /// <summary>
        /// Incrémenté à chaque changement de photo. Sert uniquement à forcer le réaffichage :
        /// le chemin du fichier ne change pas, donc l'image resterait en cache sans cela.
        /// </summary>
        public int AvatarVersion
        {
            get => _avatarVersion;
            set => Set(ref _avatarVersion, value);
        }

        /// <summary>Première lettre du pseudo, pour la pastille quand il n'y a pas de photo.</summary>
        [JsonIgnore] public string Initial => string.IsNullOrWhiteSpace(_name) ? "?" : _name.Substring(0, 1).ToUpperInvariant();
    }
}
