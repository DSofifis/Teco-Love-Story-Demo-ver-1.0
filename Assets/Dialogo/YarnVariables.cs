namespace Yarn.Unity.Variables {

    using Yarn.Unity;

    [System.CodeDom.Compiler.GeneratedCode("YarnSpinner", "3.3.2.0")]
    public partial class YarnVariables : Yarn.Unity.InMemoryVariableStorage, Yarn.Unity.IGeneratedVariableStorage {
        // Accessor for String $tn
        public string Tn {
            get => this.GetValueOrDefault<string>("$tn");
            set => this.SetValue<string>("$tn", value);
        }

        // Accessor for Bool $tnTieneNumeroDeMarcos
        public bool TnTieneNumeroDeMarcos {
            get => this.GetValueOrDefault<bool>("$tnTieneNumeroDeMarcos");
            set => this.SetValue<bool>("$tnTieneNumeroDeMarcos", value);
        }

        // Accessor for Bool $marcosTieneNumeroDeTn
        public bool MarcosTieneNumeroDeTn {
            get => this.GetValueOrDefault<bool>("$marcosTieneNumeroDeTn");
            set => this.SetValue<bool>("$marcosTieneNumeroDeTn", value);
        }

        // Accessor for Bool $tnTieneNumeroDeValentino
        public bool TnTieneNumeroDeValentino {
            get => this.GetValueOrDefault<bool>("$tnTieneNumeroDeValentino");
            set => this.SetValue<bool>("$tnTieneNumeroDeValentino", value);
        }

        // Accessor for Bool $tnConoceEdificioValentino
        public bool TnConoceEdificioValentino {
            get => this.GetValueOrDefault<bool>("$tnConoceEdificioValentino");
            set => this.SetValue<bool>("$tnConoceEdificioValentino", value);
        }

        // Accessor for Bool $tnBano
        public bool TnBano {
            get => this.GetValueOrDefault<bool>("$tnBano");
            set => this.SetValue<bool>("$tnBano", value);
        }

        // Accessor for Bool $valentinoAbrigo
        public bool ValentinoAbrigo {
            get => this.GetValueOrDefault<bool>("$valentinoAbrigo");
            set => this.SetValue<bool>("$valentinoAbrigo", value);
        }

        // Accessor for Number $afinidadAzrael
        public float AfinidadAzrael {
            get => this.GetValueOrDefault<float>("$afinidadAzrael");
            set => this.SetValue<float>("$afinidadAzrael", value);
        }

        // Accessor for Number $afinidadValentino
        public float AfinidadValentino {
            get => this.GetValueOrDefault<float>("$afinidadValentino");
            set => this.SetValue<float>("$afinidadValentino", value);
        }

        // Accessor for Number $afinidadMarcos
        public float AfinidadMarcos {
            get => this.GetValueOrDefault<float>("$afinidadMarcos");
            set => this.SetValue<float>("$afinidadMarcos", value);
        }

        // Accessor for Bool $personajePersonalizado
        public bool PersonajePersonalizado {
            get => this.GetValueOrDefault<bool>("$personajePersonalizado");
            set => this.SetValue<bool>("$personajePersonalizado", value);
        }

        // Accessor for Bool $cocheEstacionado
        public bool CocheEstacionado {
            get => this.GetValueOrDefault<bool>("$cocheEstacionado");
            set => this.SetValue<bool>("$cocheEstacionado", value);
        }

    }
}
