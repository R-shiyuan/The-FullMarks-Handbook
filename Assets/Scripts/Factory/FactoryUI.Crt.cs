using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace University.Factory
{
    public sealed partial class FactoryUI
    {
        sealed class CrtTextBinding
        {
            public TMP_Text Text;
            public TMP_FontAsset Font;
            public Material Plain,Glow;
        }
        readonly List<CrtTextBinding> _crtTextBindings=new List<CrtTextBinding>();
        readonly Dictionary<Material,Material> _crtGlowMaterials=new Dictionary<Material,Material>();
        FactoryCrtOverlay _crtOverlay;
        bool _lastTextCrt;
        bool _crtTextDirty=true;

        void ConfigureTerminalCrt()
        {
            if(!_skin.CrtOverlay)return;
            _raster.SetActive(false);
            var screen=Make(Sheet,"CRTScreen",1056,738,0,0);
            _crtOverlay=screen.gameObject.AddComponent<FactoryCrtOverlay>();
            _crtOverlay.Configure(_skin.CrtOverlay);
            _raster=screen.gameObject;
        }
        void UpdateTerminalCrt(FactorySession s)
        {
            if(!_skin)return;
            bool active=s.Crt&&_surface.gameObject.activeSelf&&Modal.gameObject.activeSelf;
            if(_crtOverlay)_crtOverlay.RefreshDimensions();
            if(!_crtTextDirty&&_lastTextCrt==active)return;
            _crtTextDirty=false;_lastTextCrt=active;
            foreach(var binding in _crtTextBindings)
            {
                var t=binding.Text;if(!t)continue;
                if(t.fontSharedMaterial==binding.Glow)
                {
                    t.fontSharedMaterial=t.font==binding.Font?binding.Plain:t.font.material;
                    t.UpdateMeshPadding();
                }
            }
            _crtTextBindings.Clear();
            if(!active||!_skin.TerminalGlow)return;
            foreach(var t in Sheet.GetComponentsInChildren<TMP_Text>(true))
            {
                // Only the terminal face; paper pages and other game fonts are untouched.
                if(t.font!=_skin.Terminal)continue;
                var plain=t.fontSharedMaterial?t.fontSharedMaterial:t.font.material;
                if(!_crtGlowMaterials.TryGetValue(plain,out var glow))
                {
                    glow=new Material(_skin.TerminalGlow){name="Factory terminal glow instance",hideFlags=HideFlags.HideAndDontSave};
                    glow.SetTexture("_MainTex",plain.mainTexture);
                    foreach(string property in new[]{"_TextureWidth","_TextureHeight","_GradientScale","_WeightNormal","_WeightBold"})
                        if(plain.HasProperty(property))glow.SetFloat(property,plain.GetFloat(property));
                    _crtGlowMaterials.Add(plain,glow);
                    if(_crtOverlay)_crtOverlay.OwnTextMaterial(glow);
                }
                _crtTextBindings.Add(new CrtTextBinding{Text=t,Font=t.font,Plain=plain,Glow=glow});
                t.fontSharedMaterial=glow;t.UpdateMeshPadding();
            }
        }
        void DisposeTerminalCrt()
        {
            // Materials are owned by the screen component and released when its hierarchy dies,
            // including verification owners destroyed without calling UI.Dispose().
            _crtGlowMaterials.Clear();_crtTextBindings.Clear();
        }
    }
}
