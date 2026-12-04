using Godot;
namespace BlastCircuit.Arena.Models;

/// <summary>Crush stand-ins for closing walls and returning cover; short fixed limbs keep their proportions.</summary>
public partial class BomberModel
{
    public void AnimateCrush(float age)
    {
        ShowName(false);_stars.Visible=false;
        foreach(var eye in _eyes)eye.Visible=false;
        foreach(var eye in _spiralEyes)eye.Visible=false;
        foreach(var eye in _squintEyes)eye.Visible=true;
        float struggle=Mathf.Sin(age*24)*(1-Mathf.SmoothStep(.6f,1.1f,age));
        _leftArm.Rotation=new(-.4f+struggle*.35f,0,-1.15f);
        _rightArm.Rotation=new(-.4f-struggle*.35f,0,1.15f);
        _leftLeg.Rotation=new(struggle*.3f,0,-.24f);
        _rightLeg.Rotation=new(-struggle*.3f,0,.24f);
        _head.Rotation=new(0,0,struggle*.08f);
        _antenna.Rotation=new(struggle*.3f,0,Mathf.Sin(age*29)*.24f*Mathf.Exp(-age*2));
    }

    /// <summary>
    /// Returning-cover stand-in: squeezed eyes and raised gloves while shoved up, a wide-eyed
    /// balancing windmill on top, then a dizzy starfish spin after <paramref name="launchAt"/>.
    /// </summary>
    public void AnimateCoverPop(float age,float launchAt)
    {
        ShowName(false);_stars.Visible=false;
        bool shoved=age<.42f,flying=age>=launchAt;
        int frame=(int)(age*18)%SpiralFrames;
        foreach(var eye in _eyes){eye.Visible=!shoved&&!flying;eye.Scale=new(1.4f,1.25f,1);}
        foreach(var eye in _squintEyes)eye.Visible=shoved;
        foreach(var eye in _spiralEyes){eye.Visible=flying;if(flying)eye.Mesh=SpiralMeshes[(eye.Position.X,frame)];}
        _leftArm.Position=new(-.25f,.68f,0);_rightArm.Position=new(.25f,.68f,0);
        _leftLeg.Position=new(-.15f,.37f,0);_rightLeg.Position=new(.15f,.37f,0);
        if(flying)
        {
            float flap=Mathf.Sin(age*30)*.2f;
            _leftArm.Rotation=new(-1.6f,0,-1.2f+flap);_rightArm.Rotation=new(-1.6f,0,1.2f-flap);
            _leftLeg.Rotation=new(.2f,0,-.55f-flap);_rightLeg.Rotation=new(-.2f,0,.55f+flap);
            _head.Rotation=new(0,0,Mathf.Sin(age*13)*.12f);
        }
        else if(shoved)
        {
            float kick=Mathf.Sin(age*28);
            _leftArm.Rotation=new(-2.8f,0,-.35f+kick*.12f);_rightArm.Rotation=new(-2.8f,0,.35f-kick*.12f);
            _leftLeg.Rotation=new(kick*.45f,0,-.15f);_rightLeg.Rotation=new(-kick*.45f,0,.15f);
            _head.Rotation=new(-.12f,0,kick*.05f);
        }
        else
        {
            // Both gloves windmill for balance while the face stares straight at the camera.
            float windmill=Mathf.PosMod(age*19,Mathf.Tau);
            _leftArm.Rotation=new(windmill,0,-.85f);_rightArm.Rotation=new(windmill+Mathf.Pi,0,.85f);
            _leftLeg.Rotation=new(0,0,-.08f);_rightLeg.Rotation=new(0,0,.08f);
            _head.Rotation=new(.1f,0,Mathf.Sin(age*24)*.06f);
        }
        _antenna.Rotation=new(Mathf.Sin(age*31)*.3f,0,Mathf.Sin(age*27+1)*(flying?.45f:.2f));
    }
}
