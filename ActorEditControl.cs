using OpenTK;
using OpenTK.Audio.OpenAL;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using System.Xml.Linq;

namespace SharpOcarina
{
    public partial class ActorEditControl : UserControl
    {
        public delegate void UpdateFormDelegate();
        public UpdateFormDelegate UpdateForm = null;

        public int cacheId = 0xFFFF;

        public OpenTK.Vector3d CenterPoint = new OpenTK.Vector3d();

        public MainForm mainform;

        public List<ZActor> Actors = new List<ZActor>();

        private readonly ActorTextLinks actorTextLinks;
        private readonly List<Tuple<ZScene.ZRoom, ZActor>> relatedActors = new List<Tuple<ZScene.ZRoom, ZActor>>();

        public ActorEditControl()
        {
            InitializeComponent();
            actorTextLinks = new ActorTextLinks(ActorTextBox, FocusRelatedActor);
        }

        private void FocusRelatedActor(int index)
        {
            if (mainform == null || index >= relatedActors.Count)
                return;

            var target = relatedActors[index];
            mainform.SelectAndFocusActor(target.Item1, target.Item2);
        }

        public bool IsTransitionActor = false;
        public bool IsSpawnActor = false;

        public int ActorNumber
        {
            get { return ActorComboBox.SelectedIndex; }
            set { ActorComboBox.SelectedValue = value; }
        }

        public void SetUpdateDelegate(UpdateFormDelegate Delegate)
        {
            UpdateForm = Delegate;
            UpdateActorEdit();
        }

        public void SetLabels(string TypeName, string GroupLabel)
        {
            groupBox3.Text = GroupLabel;
           // button6.Text = "Add " + TypeName;
          //  button5.Text = "Delete " + TypeName;
           // DuplicateButton.Text = "Duplicate " + TypeName;
        }

        public void SetSize()
        {
            if (!IsTransitionActor && !IsSpawnActor)
            {
                ActorVariableListBox.Size = new Size(ActorVariableListBox.Size.Width, ActorVariableListBox.Height + 52);
                ActorTextBox.Size = new Size(ActorTextBox.Size.Width, ActorTextBox.Height + 52);
            }
        }

        public void SetActors(ref List<ZActor> ActorList)
        {
            Actors = ActorList;
            UpdateActorEdit();
        }

        public void ClearActors()
        {
            Actors = new List<ZActor>();
            CenterPoint = new OpenTK.Vector3d();
        }

        private void AddButton_Click(object sender, EventArgs e)
        {

            if (Actors == null || UpdateForm == null) throw new Exception("Interface values not set");

            mainform.StoreUndo((IsTransitionActor) ? 2 : (IsSpawnActor) ? 3 : 1);

            ushort variable = 0;
            ushort number = !MainForm.settings.MajorasMask ? (ushort)0x0015 : (ushort)0x000E;
            if (IsTransitionActor && MainForm.CurrentScene.SpecialObject == 0x0003) number = 0x002E;
            else if (IsTransitionActor && MainForm.CurrentScene.SpecialObject == 0x0002) number = 0x0023;
            else if (IsSpawnActor) {number = 0x0000; variable = 0x0FFF; }

            if (Control.ModifierKeys == Keys.Shift)
            {
                //create in front of the camera

                double RotYRad = (Camera.Rot.Y / 180.0f * Math.PI);
                double RotXRad = (Camera.Rot.X / 180.0f * Math.PI);

                Vector3d truepos = mainform.GetTrueCameraPosition();

                if (Camera.Rot.X >= 90.0f || Camera.Rot.X <= -90.0f)
                {
                    truepos.Y -= (float)Math.Sin(RotXRad) * Camera.CameraCoeff * 2.0f * 1115f;
                }
                else
                {
                    truepos.X += (float)Math.Sin(RotYRad) * Camera.CameraCoeff * 2.0f * 1115f;
                    truepos.Z -= (float)Math.Cos(RotYRad) * Camera.CameraCoeff * 2.0f * 1115f;
                    truepos.Y -= (float)Math.Sin(RotXRad) * Camera.CameraCoeff * 2.0f * 1115f;
                }

                truepos.X = Helpers.Clamp(truepos.X, -32767, 32767);
                truepos.Y = Helpers.Clamp(truepos.Y, -32767, 32767);
                truepos.Z = Helpers.Clamp(truepos.Z, -32767, 32767);

                Actors.Add(new ZActor(number, (short)truepos.X, (short)truepos.Y, (short)truepos.Z, 0.0f, 0.0f, 0.0f, variable));

            }
            else
            { 

                Actors.Add(new ZActor(0x00, 0x00, 0x00, 0x00, number, 0.0f, 0.0f, 0.0f, 0.0f, variable));

            }

            MainForm.actorpick = IsTransitionActor ? MainForm._Transition_ : IsSpawnActor ? MainForm._Spawn_ : MainForm._Actor_;

            UpdateActorEdit(true);
            UpdateForm();
          //  numericUpDown3.Value = numericUpDown3.Maximum;
            
        }

        private void button5_Click(object sender, EventArgs e)
        {

            DeleteActor();
        }

        public void DeleteActor()
        {
            if (Actors == null || UpdateForm == null) throw new Exception("Interface values not set");

            if (ActorComboBox.SelectedIndex == -1) return;

            mainform.StoreUndo((IsTransitionActor) ? 2 : (IsSpawnActor) ? 3 : 1);

            Actors.Remove(Actors[ActorComboBox.SelectedIndex]);
            ActorComboBox.SelectedIndex -= 1;
            UpdateActorEdit();
            UpdateForm();
        }


        private void ShowHideControls()
        {
            if (IsTransitionActor == false)
            {
                // show
                ActorXRot.Visible = true;
                ActorZRot.Visible = true;
                label16.Visible = true;
                label14.Visible = true;

                // hide
                FrontRoomLabel.Visible = false;
                label3.Visible = false;
                label1.Visible = false;
                label4.Visible = false;
                FrontSwitchBox.Visible = false;
                FrontCamBox.Visible = false;
                BackSwitchBox.Visible = false;
                BackCamBox.Visible = false;

                if (IsSpawnActor)
                {
                    FrontRoomLabel.Visible = true;
                    FrontRoomLabel.Text = "      Room:";
                    FrontSwitchBox.Visible = true;
                }


                

            }
            else
            {
                // show
                FrontRoomLabel.Visible = true;
                label3.Visible = true;
                label1.Visible = true;
                label4.Visible = true;
                FrontSwitchBox.Visible = true;
                FrontCamBox.Visible = true;
                BackSwitchBox.Visible = true;
                BackCamBox.Visible = true;

                // hide
                ActorXRot.Visible = false;
                ActorZRot.Visible = false;
                label16.Visible = false;
                label14.Visible = false;

                FrontRoomLabel.Text = "Front Room:";



            }
            if (!IsSpawnActor && !IsTransitionActor)
            {
                ActorCopyButton.Visible = true;
                ActorPasteButton.Visible = true;
            }
            else
            {
                ActorCopyButton.Visible = false;
                ActorPasteButton.Visible = false;
            }
          //  if (IsSpawnActor) DatabaseButton.Visible = false;
        }

        public void UpdateActorEdit(bool add = false)
        {
            ShowHideControls();
            actorTextLinks.Clear();
            relatedActors.Clear();
            ActorTextBox.Visible = false;

            ActorXRot.Hexadecimal = MainForm.settings.HexRotations;
            ActorYRot.Hexadecimal = MainForm.settings.HexRotations;
            ActorZRot.Hexadecimal = MainForm.settings.HexRotations;

            if (Actors != null && Actors.Count != 0)
            {
                //numericUpDown3.Minimum = 1;
                //numericUpDown3.Maximum = Actors.Count;
                ActorComboBox.Enabled = true;

                int previndex = ActorComboBox.SelectedIndex;
                if (add) previndex = ActorComboBox.Items.Count;
                ActorComboBox.Items.Clear();
                

                int incr = 0;
                ushort ActorID;
                foreach (ZActor actor in Actors)
                {
                    ActorItem item = new ActorItem();

                    ActorID = !MainForm.settings.MajorasMask ? actor.Number : (ushort)(actor.Number & 0x0FFF);


                    if (MainForm.ActorCache.ContainsKey(ActorID))
                        item.Text = incr + "- " + MainForm.ActorCache[ActorID].name;
                    else
                        item.Text = incr + "- " + XMLreader.getActorName(ActorID.ToString("X4"));
                    item.Value = incr;
                    ActorComboBox.Items.Add(item);
                    incr++;
                }


                if (previndex == -1) ActorComboBox.SelectedIndex = 0;
                else if (ActorComboBox.Items.Count - 1 >= previndex) ActorComboBox.SelectedIndex = previndex;
                else ActorComboBox.SelectedIndex = 0;


                ActorNumberBox.Value = Actors[ActorComboBox.SelectedIndex].Number;
                ActorVariableBox.Value = Actors[ActorComboBox.SelectedIndex].Variable;
                ActorXPos.Value = (decimal)Actors[ActorComboBox.SelectedIndex].XPos;
                ActorYPos.Value = (decimal)Actors[ActorComboBox.SelectedIndex].YPos;
                ActorZPos.Value = (decimal)Actors[ActorComboBox.SelectedIndex].ZPos;
                ActorYRot.Value = (decimal)Actors[ActorComboBox.SelectedIndex].YRot;

                if (IsTransitionActor == false)
                {
                    ActorXRot.Value = (decimal)Actors[ActorComboBox.SelectedIndex].XRot;
                    ActorZRot.Value = (decimal)Actors[ActorComboBox.SelectedIndex].ZRot;
                    if (IsSpawnActor)
                    {
                        FrontSwitchBox.Value = Actors[ActorComboBox.SelectedIndex].SpawnRoom;
                    }
                }
                else
                {
                    FrontSwitchBox.Value = Actors[ActorComboBox.SelectedIndex].FrontSwitchTo;
                    FrontCamBox.Value = Actors[ActorComboBox.SelectedIndex].FrontCamera;
                    BackSwitchBox.Value = Actors[ActorComboBox.SelectedIndex].BackSwitchTo;
                    BackCamBox.Value = Actors[ActorComboBox.SelectedIndex].BackCamera;
                }


                foreach (Control Ctrl in panel2.Controls)
                    Ctrl.Enabled = true;

                if (MainForm.settings.MajorasMask && MainForm.settings.IgnoreMMDaySystem == true)
                {
                    ActorYRot.Enabled = XMLreader.getActorNoMMYRot(Actors[ActorComboBox.SelectedIndex].Number.ToString("X4")) == 0;
                }

                ActorID = !MainForm.settings.MajorasMask ? Actors[ActorComboBox.SelectedIndex].Number : (ushort)(Actors[ActorComboBox.SelectedIndex].Number & 0x0FFF);

                if (ActorID != cacheId)
                {
                    int propertyprevindex = ActorVariableListBox.SelectedIndex;
                    bool wasswitchflag = false;
                    if (ActorVariableListBox.SelectedIndex != -1 && ActorVariableListBox.Items.Count > ActorVariableListBox.SelectedIndex)
                    {
                        ActorProperty prevprop = (ActorVariableListBox.Items[ActorVariableListBox.SelectedIndex] as ActorProperty);
                        if (prevprop.Name.ToLower().Contains("switch flag")) wasswitchflag = true;
                    }
                    ActorVariableListBox.Items.Clear();
                    List<ActorProperty> properties;
                    if (MainForm.ActorCache.ContainsKey(ActorID))
                        properties = new List<ActorProperty>(MainForm.ActorCache[ActorID].actorproperties);
                    else
                    {
                        
                        properties = XMLreader.getActorProperties(ActorID.ToString("X4"));
                        if (MainForm.settings.MajorasMask && MainForm.settings.IgnoreMMDaySystem == false && !IsTransitionActor && !IsSpawnActor)
                        {
                            properties.Add(new ActorProperty(0xFF80, "X Rotation (degrees)","XRot"));
                            properties.Add(new ActorProperty(0xFF80, "Y Rotation (degrees)", "YRot"));
                            properties.Add(new ActorProperty(0xFF80, "Z Rotation (degrees)", "ZRot"));
                            properties.Add(new ActorProperty(0x4, "Spawn on Day 0", "XRot"));
                            properties.Add(new ActorProperty(0x2, "Spawn on Night 0", "XRot"));
                            properties.Add(new ActorProperty(0x1, "Spawn on Day 1", "XRot"));
                            properties.Add(new ActorProperty(0x40, "Spawn on Night 1", "ZRot"));
                            properties.Add(new ActorProperty(0x20, "Spawn on Day 2", "ZRot"));
                            properties.Add(new ActorProperty(0x10, "Spawn on Night 2", "ZRot"));
                            properties.Add(new ActorProperty(0x8, "Spawn on Day 3", "ZRot"));
                            properties.Add(new ActorProperty(0x4, "Spawn on Night 3", "ZRot"));
                            properties.Add(new ActorProperty(0x2, "Spawn on Day 4", "ZRot"));
                            properties.Add(new ActorProperty(0x1, "Spawn on Night 4", "ZRot"));
                            properties.Add(new ActorProperty(0x7F, "Camera index", "YRot"));
                        }
                    }

                    #if DEBUG
                    HookExtraProperties(ref properties);
                    #endif

                    int p = 0;
                    foreach (ActorProperty property in properties)
                    {
                        ActorVariableListBox.Items.Add(property);
                        if (wasswitchflag && property.Name.ToLower().Contains("switch flag")) propertyprevindex = p;
                        p++;
                    }
                    if (ActorVariableListBox.Items.Count > 0 && ActorVariableListBox.Items.Count - 1 >= propertyprevindex) ActorVariableListBox.SelectedIndex = propertyprevindex;
                    cacheId = ActorID;
                }
                Actors[ActorComboBox.SelectedIndex].ResizeExtraData(ActorVariableListBox.Items.Cast<ActorProperty>());
                
                if (ActorVariableListBox.Items.Count > 0)
                {
                    if (ActorVariableListBox.SelectedIndex < 0) ActorVariableListBox.SelectedIndex = 0;
                    ActorProperty prop = (ActorVariableListBox.Items[ActorVariableListBox.SelectedIndex] as ActorProperty);
                    ActorListBoxValue.Enabled = true;
                    ActorPropertyBool.Enabled = true;
                    ActorVariableListBox.Enabled = true;
                    ActorPropertyLabel.Enabled = true;
                    PresetDropdown.Enabled = PresetDropdown.Visible = (prop.DropdItems != null && prop.DropdItems.Count != null && prop.DropdItems.Count > 0);
                    PresetDropdown.Items.Clear();


                    // SetNumericUpDownValue(ActorListBoxValue, (Actors[ActorComboBox.SelectedIndex].Variable & prop.Mask) >> prop.Position);
                    ActorListBoxValue.Minimum = 0;
                    ActorListBoxValue.Maximum = uint.MaxValue;

                    int propvalue = Actors[ActorComboBox.SelectedIndex].GetPropertyValue(prop); 
                    ActorListBoxValue.Value = prop.Target == "ExtraData" ? (decimal)unchecked((uint)propvalue) : propvalue;

                    ActorListBoxValue.Maximum = prop.Max;
                    ActorListBoxValue.Hexadecimal = !prop.Decimal;

                    ActorListBoxValue.Visible = (ActorListBoxValue.Maximum > 1);

                    ActorPropertyBool.Visible = (prop.Max == 1 && prop.DropdItems.Count == 0);

                    ActorPropertyBool.Checked = (propvalue & 1) == 1;

                    bool HasSwitchFlag = prop.Name.ToLower().Contains("switch flag");
                    bool HasChestFlag = prop.Name.ToLower().Contains("chest flag");
                    bool HasCollectibleFlag = prop.Name.ToLower().Contains("collectible flag");
                    bool HasPathway = IsPathwayProperty(prop);

                    if (HasSwitchFlag || HasPathway)
                    {
                        ActorPropertyFlagName.Visible = true;
                        ActorPropertyRenameFlag.Visible = true;
                        var names = HasSwitchFlag ? MainForm.CurrentScene.SwitchFlagNames : MainForm.CurrentScene.PathwayNames;
                        ActorPropertyFlagName.Text = names.TryGetValue(propvalue, out string name) ? name : "";
                    }
                    else
                    {
                        ActorPropertyFlagName.Visible = false;
                        ActorPropertyRenameFlag.Visible = false;
                    }

                    if (prop.DropdItems.Count > 0)
                    {
                        PresetDropdown.Items.AddRange(prop.DropdItems.ToArray());
                        PresetDropdown.SelectedIndex = 0;

                        foreach (SongItem preset in PresetDropdown.Items)
                        {
                            if (Convert.ToUInt32(preset.Value) == ActorListBoxValue.Value && (preset.Text != "Unknown"))
                            {
                                PresetDropdown.SelectedItem = preset;
                                break;
                            }


                        }
                    }
                    if (prop.DropdItems.Count == 0 && (HasSwitchFlag || HasChestFlag || HasCollectibleFlag || HasPathway))
                    {
                        int entryIndex = 0;
                        int roomIndex = 0;
                        List<MainForm.FlagEntryInfo> switchflags = new List<MainForm.FlagEntryInfo>();
                        bool found = false;

                        int cachepropid = -1;
                        string propname = "";
                        if (HasSwitchFlag) { cachepropid = 0; propname = "Switch Flag "; }
                        else if (HasChestFlag) { cachepropid = 1; propname = "Chest Flag "; }
                        else if (HasCollectibleFlag) { cachepropid = 2; propname = "Collectible Flag "; }
                        else if (HasPathway) { cachepropid = 3; propname = "Pathway ID "; }

                        foreach (ZScene.ZRoom room in MainForm.CurrentScene.Rooms)
                        {
                            entryIndex = -1;
                            foreach (ZActor actor in room.ZActors)
                            {
                                entryIndex++;

                                if (actor == Actors[ActorComboBox.SelectedIndex]) continue;
                                ushort actorid = !MainForm.settings.MajorasMask ? actor.Number : (ushort)(actor.Number & 0x0FFF);

                                if (!MainForm.ActorCache.ContainsKey(actorid)) continue;
                                ActorProperty cacheprop = null;
                                if (cachepropid == 0) cacheprop = MainForm.ActorCache[actorid].switchFlag;
                                else if (cachepropid == 1) cacheprop = MainForm.ActorCache[actorid].chestFlag;
                                else if (cachepropid == 2) cacheprop = MainForm.ActorCache[actorid].collectibleFlag;
                                else if (cachepropid == 3) cacheprop = MainForm.ActorCache[actorid].pathwayID;
                                if (cacheprop == null) continue;

                                int flag = actor.GetPropertyValue(cacheprop);
                                if (flag != ActorListBoxValue.Value) continue;

                                string name = MainForm.ActorCache[actorid].name;
                                string roomName = roomIndex.ToString("d") + ". " + room.ModelShortFilename;

                                switchflags.Add(new MainForm.FlagEntryInfo(flag, roomName, name, entryIndex, relatedActors.Count, actor.Variable.ToString("X4")));
                                relatedActors.Add(Tuple.Create(room, actor));
                                found = true;
                            }
                            roomIndex++;
                        }
                        entryIndex = -1;
                        foreach (ZActor actor in MainForm.CurrentScene.Transitions)
                        {
                            entryIndex++;

                            if (actor == Actors[ActorComboBox.SelectedIndex]) continue;
                            
                            ushort actorid = !MainForm.settings.MajorasMask ? actor.Number : (ushort)(actor.Number & 0x0FFF);

                            if (!MainForm.ActorCache.ContainsKey(actorid)) continue;

                            ActorProperty cacheprop = null;
                            if (cachepropid == 0) cacheprop = MainForm.ActorCache[actorid].switchFlag;
                            else if (cachepropid == 1) cacheprop = MainForm.ActorCache[actorid].chestFlag;
                            else if (cachepropid == 2) cacheprop = MainForm.ActorCache[actorid].collectibleFlag;
                            else if (cachepropid == 3) cacheprop = MainForm.ActorCache[actorid].pathwayID;
                            if (cacheprop == null) continue;

                           
                            int flag = actor.GetPropertyValue(cacheprop);
                            if (flag != ActorListBoxValue.Value) continue;

                            string name = MainForm.ActorCache[actorid].name;


                            switchflags.Add(new MainForm.FlagEntryInfo(flag, "", name, entryIndex, relatedActors.Count, actor.Variable.ToString("X4")));
                            relatedActors.Add(Tuple.Create((ZScene.ZRoom)null, actor));
                            found = true;
                        }

                        if (found)
                        {

                            switchflags = switchflags.OrderBy(x => x.room).ToList();

                            string message = @"{\rtf1\ansi\deff0{\colortbl;\red0\green0\blue0;\red0\green0\blue255;} \cf2\b " + propname + ((int)ActorListBoxValue.Value).ToString("X2") + " used by..." + @"\b0\cf1  ";

                            MainForm.FlagLogInfo flag2 = new MainForm.FlagLogInfo((int)ActorListBoxValue.Value);

                            foreach (MainForm.FlagEntryInfo match in switchflags)
                                flag2.processEntry(match, true);

                            message += flag2.getMsg();

                            actorTextLinks.SetRtf(message + "}");
                        }
                    }
                }
                else
                {
                    ActorListBoxValue.Enabled = false;
                    ActorVariableListBox.Enabled = false;
                    ActorPropertyLabel.Enabled = false;
                    ActorPropertyBool.Enabled = ActorPropertyBool.Visible = false;
                    ActorListBoxValue.Value = 0;
                    PresetDropdown.Enabled = PresetDropdown.Visible = false;
                    ActorPropertyFlagName.Visible = false;
                    ActorPropertyRenameFlag.Visible = false;

                }
                ActorTextBox.Visible = (ActorTextBox.Text != "");



                DeleteButton.Enabled = true;
                AddButton.Enabled = true;
                DuplicateButton.Enabled = true;
                XPosStrip.Enabled = true;
                YPosStrip.Enabled = true;
                ZPosStrip.Enabled = true;
                DatabaseButton.Enabled = true;
                ActorCopyButton.Enabled = true;
                ActorPasteButton.Enabled = true;

                /*
                List<String> variables = XMLreader.getTransitionVars(Actors[ActorComboBox.SelectedIndex].Number.ToString("X4"));
                foreach (String s in variables)
                {
                    ToolStripMenuItem item = new ToolStripMenuItem();
                    item.Name = s.Split('|')[0];
                    item.Text = s.Split('|')[1];
                    item.Click += new EventHandler(ChangeTransVariable);
                    TransVarDropdown.DropDownItems.Add(item);
                }
                */

            }
            else
            {
               // numericUpDown3.Minimum = 0;
              //  numericUpDown3.Maximum = 0;
                ActorComboBox.SelectedValue = 0;
                ActorComboBox.Enabled = false;

                ActorNumberBox.Value = 0;
                ActorVariableBox.Value = 0;
                ActorXPos.Value = 0;
                ActorYPos.Value = 0;
                ActorZPos.Value = 0;
                ActorYRot.Value = 0;

                ActorXRot.Value = 0;
                ActorZRot.Value = 0;

                foreach (Control Ctrl in panel2.Controls)
                    Ctrl.Enabled = false;

                DeleteButton.Enabled = false;
                AddButton.Enabled = true;
                DuplicateButton.Enabled = false;
                XPosStrip.Enabled = false;
                YPosStrip.Enabled = false;
                ZPosStrip.Enabled = false;
                DatabaseButton.Enabled = false;
                ActorCopyButton.Enabled = false;
                ActorPasteButton.Enabled = false;
            }
        }

#if DEBUG
        partial void HookExtraProperties(ref List<ActorProperty> properties);

#endif

        public void UpdateActorEdit_Faster()
        {
            if (Actors != null && Actors.Count != 0 && ActorComboBox.SelectedIndex != -1)
            {
                ActorNumberBox.Value = Actors[ActorComboBox.SelectedIndex].Number;
                ActorVariableBox.Value = Actors[ActorComboBox.SelectedIndex].Variable;
                ActorXPos.Value = (decimal)Actors[ActorComboBox.SelectedIndex].XPos;
                ActorYPos.Value = (decimal)Actors[ActorComboBox.SelectedIndex].YPos;
                ActorZPos.Value = (decimal)Actors[ActorComboBox.SelectedIndex].ZPos;
                ActorYRot.Value = (decimal)Actors[ActorComboBox.SelectedIndex].YRot;
            }
        }

        private void UpdateActorData()
        {

            mainform.StoreUndo((IsTransitionActor) ? 2 : (IsSpawnActor) ? 3 : 1);

            Actors[ActorComboBox.SelectedIndex].Number = (ushort)ActorNumberBox.Value;
            Actors[ActorComboBox.SelectedIndex].Variable = (ushort)ActorVariableBox.Value;
            Actors[ActorComboBox.SelectedIndex].XPos = (short)ActorXPos.Value;
            Actors[ActorComboBox.SelectedIndex].YPos = (short)ActorYPos.Value;
            Actors[ActorComboBox.SelectedIndex].ZPos = (short)ActorZPos.Value;
            Actors[ActorComboBox.SelectedIndex].YRot = (short)ActorYRot.Value;

            if (IsTransitionActor == false)
            {
                Actors[ActorComboBox.SelectedIndex].XRot = (short)ActorXRot.Value;
                Actors[ActorComboBox.SelectedIndex].ZRot = (short)ActorZRot.Value;
                if (IsSpawnActor)
                {
                    Actors[ActorComboBox.SelectedIndex].SpawnRoom = (byte)FrontSwitchBox.Value;
                }
            }
            else
            {
                Actors[ActorComboBox.SelectedIndex].FrontSwitchTo = (byte)FrontSwitchBox.Value;
                Actors[ActorComboBox.SelectedIndex].FrontCamera = (byte)FrontCamBox.Value;
                Actors[ActorComboBox.SelectedIndex].BackSwitchTo = (byte)BackSwitchBox.Value;
                Actors[ActorComboBox.SelectedIndex].BackCamera = (byte)BackCamBox.Value;
            }

            UpdateActorEdit();
            UpdateForm();
        }



        private void ActorPosX_ValueChanged(object sender, EventArgs e)
        {
            if (Control.ModifierKeys == Keys.Shift && short.MaxValue - Math.Abs(ActorXPos.Value) > 20)
                ActorXPos.Value += (ActorXPos.Value - (decimal)Actors[ActorComboBox.SelectedIndex].XPos) * 19;

            UpdateActorData();
        }

        private void ActorPosY_ValueChanged(object sender, EventArgs e)
        {
            if (Control.ModifierKeys == Keys.Shift && short.MaxValue - Math.Abs(ActorYPos.Value) > 20)
                ActorYPos.Value += (ActorYPos.Value - (decimal)Actors[ActorComboBox.SelectedIndex].YPos) * 19;

            UpdateActorData();
        }

        private void ActorPosZ_ValueChanged(object sender, EventArgs e)
        {
            if (Control.ModifierKeys == Keys.Shift && short.MaxValue - Math.Abs(ActorZPos.Value) > 20)
                ActorZPos.Value += (ActorZPos.Value - (decimal)Actors[ActorComboBox.SelectedIndex].ZPos) * 19;

            UpdateActorData();
        }




        private void ActorRotX_ValueChanged(object sender, EventArgs e)
        {
            if (Control.ModifierKeys == Keys.Shift && short.MaxValue - Math.Abs(ActorXRot.Value) > 1820)
                ActorXRot.Value += (ActorXRot.Value - (decimal)Actors[ActorComboBox.SelectedIndex].XRot) * 9;
            UpdateActorData();
        }

        private void ActorRotY_ValueChanged(object sender, EventArgs e)
        {
            if (Control.ModifierKeys == Keys.Shift && short.MaxValue - Math.Abs(ActorYRot.Value) > 1820)
                ActorYRot.Value += (ActorYRot.Value - (decimal)Actors[ActorComboBox.SelectedIndex].YRot) * 9;
            UpdateActorData();
        }

        private void ActorRotZ_ValueChanged(object sender, EventArgs e)
        {
            if (Control.ModifierKeys == Keys.Shift && short.MaxValue - Math.Abs(ActorZRot.Value) > 1820)
                ActorZRot.Value += (ActorZRot.Value - (decimal)Actors[ActorComboBox.SelectedIndex].ZRot) * 9;
            UpdateActorData();
        }

        private void XRot_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && MainForm.settings.Degrees)
            {
                ActorXRot.Value = Helpers.Clamp(ActorXRot.Value * (decimal) 182.044444444, ActorXRot.Minimum, ActorXRot.Maximum);
                UpdateActorData();
            }
        }

        private void YRot_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && MainForm.settings.Degrees)
            {
                ActorYRot.Value = Helpers.Clamp(ActorYRot.Value * (decimal)182.044444444, ActorYRot.Minimum, ActorYRot.Maximum);
                UpdateActorData();
            }
        }

        private void ZRot_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && MainForm.settings.Degrees)
            {
                ActorZRot.Value = Helpers.Clamp(ActorZRot.Value * (decimal)182.044444444, ActorZRot.Minimum, ActorZRot.Maximum);
                UpdateActorData();
            }
            
        }

        private void Duplicate_Click(object sender, EventArgs e)
        {

            if (Actors == null || UpdateForm == null) throw new Exception("Interface values not set");

            mainform.StoreUndo((IsTransitionActor) ? 2 : (IsSpawnActor) ? 3 : 1);

            ZActor from = Actors[ActorComboBox.SelectedIndex];

            if (!MainForm.settings.DisableEasterEgg && MainForm.EasterEggPhase == 0 && from.Number == ((!MainForm.settings.MajorasMask) ? 0x0127 : 0x0092))
            {
                MainForm.EasterEggCounter++;
                if (MainForm.EasterEggCounter >= 10)
                {
                    MainForm.EasterEggPhase++;
                    MessageBox.Show("You unlocked something...", "???", MessageBoxButtons.OK, MessageBoxIcon.Hand);
                    mainform.EasterEggPhaseOne();
                }
            }
            else MainForm.EasterEggCounter = 0;

            if (Control.ModifierKeys == Keys.Shift)
            {
                //create in front of the camera

                double RotYRad = (Camera.Rot.Y / 180.0f * Math.PI);
                double RotXRad = (Camera.Rot.X / 180.0f * Math.PI);

                Vector3d truepos = mainform.GetTrueCameraPosition();

                if (Camera.Rot.X >= 90.0f || Camera.Rot.X <= -90.0f)
                {
                    truepos.Y -= (float)Math.Sin(RotXRad) * Camera.CameraCoeff * 2.0f * 1115f;
                }
                else
                {
                    truepos.X += (float)Math.Sin(RotYRad) * Camera.CameraCoeff * 2.0f * 1115f;
                    truepos.Z -= (float)Math.Cos(RotYRad) * Camera.CameraCoeff * 2.0f * 1115f;
                    truepos.Y -= (float)Math.Sin(RotXRad) * Camera.CameraCoeff * 2.0f * 1115f;
                }

                truepos.X = Helpers.Clamp(truepos.X, -32767, 32767);
                truepos.Y = Helpers.Clamp(truepos.Y, -32767, 32767);
                truepos.Z = Helpers.Clamp(truepos.Z, -32767, 32767);

                if (IsTransitionActor)
                    Actors.Add(new ZActor(from.FrontSwitchTo, from.FrontCamera, from.BackSwitchTo, from.BackCamera, from.Number, (short)truepos.X, (short)truepos.Y, (short)truepos.Z, from.YRot, from.Variable));
                else if (IsSpawnActor)
                    Actors.Add(new ZActor(from.SpawnRoom, from.Number, (short)truepos.X, (short)truepos.Y, (short)truepos.Z, from.XRot, from.YRot, from.ZRot, from.Variable));
                else
                    Actors.Add(new ZActor(from.Number, (short)truepos.X, (short)truepos.Y, (short)truepos.Z, from.XRot, from.YRot, from.ZRot, from.Variable));
            }
            else
            {
                if (IsTransitionActor)
                    Actors.Add(new ZActor(from.FrontSwitchTo, from.FrontCamera, from.BackSwitchTo, from.BackCamera, from.Number, from.XPos, from.YPos, from.ZPos, from.YRot, from.Variable));
                else if (IsSpawnActor)
                    Actors.Add(new ZActor(from.SpawnRoom, from.Number, from.XPos, from.YPos, from.ZPos, from.XRot, from.YRot, from.ZRot, from.Variable));
                else
                    Actors.Add(new ZActor(from.Number, from.XPos, from.YPos, from.ZPos, from.XRot, from.YRot, from.ZRot, from.Variable));
            }

            Actors[Actors.Count - 1].ExtraData = new List<byte>(from.ExtraData);

            MainForm.actorpick = IsTransitionActor ? MainForm._Transition_ : IsSpawnActor ? MainForm._Spawn_ : MainForm._Actor_;

            UpdateActorEdit(true);
            UpdateForm();
           // numericUpDown3.Value = numericUpDown3.Maximum;
          //  ActorComboBox.SelectedItem = ActorComboBox.Items[ActorComboBox.Items.Count - 1];
        }

        private void ActorComboBox_ValueChanged(object sender, EventArgs e)
        {
            if (Actors == null || UpdateForm == null) throw new Exception("Interface values not set");

            MainForm.actorpick = IsTransitionActor ? MainForm._Transition_ : IsSpawnActor ? MainForm._Spawn_ : MainForm._Actor_;

            UpdateActorEdit();
            //UpdateForm();
        }


        private void StickToWall(object sender, EventArgs e)
        {
            ToolStripMenuItem obj = (ToolStripMenuItem) sender;
            if (Actors == null || UpdateForm == null) throw new Exception("Interface values not set");

            ZActor from = Actors[ActorComboBox.SelectedIndex];

            String operation = obj.Name.Replace("StickTo","");
            float Xdif = 0, Ydif = 0, Zdif = 0;
            if (operation.Contains("X") && operation.Contains("plus")) Xdif = 30000;
            else if (operation.Contains("X") && operation.Contains("minus")) Xdif = -30000;
            else if (operation.Contains("Y") && operation.Contains("plus")) Ydif = 30000;
            else if (operation.Contains("Y") && operation.Contains("minus")) Ydif = -30000;
            else if (operation.Contains("Z") && operation.Contains("plus")) Zdif = 30000;
            else if (operation.Contains("Z") && operation.Contains("minus")) Zdif = -30000;
            else if (operation.Contains("XYZ") && operation.Contains("Forwards"))
            {
                double xrot = from.XRot * Math.PI / 32768.0;
                double yrot = from.YRot * Math.PI / 32768.0;
                Xdif = (float)(Math.Sin(yrot) * Math.Cos(xrot) * 30000);
                Ydif = (float)(-Math.Sin(xrot) * 30000);
                Zdif = (float)(Math.Cos(yrot) * Math.Cos(xrot) * 30000);
            }
            else if (operation.Contains("XYZ") && operation.Contains("Backwards"))
            {
                double xrot = from.XRot * Math.PI / 32768.0;
                double yrot = from.YRot * Math.PI / 32768.0;
                Xdif = (float)(-Math.Sin(yrot) * Math.Cos(xrot) * 30000);
                Ydif = (float)(Math.Sin(xrot) * 30000);
                Zdif = (float)(-Math.Cos(yrot) * Math.Cos(xrot) * 30000);
            }

            else if (operation.Contains("XYZ") && operation.Contains("Viewport"))
            {
                Vector3 direction = mainform.GetViewportForwardDirection() * 30000;
                Xdif = direction.X;
                Ydif = direction.Y;
                Zdif = direction.Z;
            }

            Vector3 newpos = mainform.MoveToCollision(new Vector3(from.XPos, from.YPos, from.ZPos), new Vector3(from.XPos + Xdif, from.YPos + Ydif, from.ZPos + Zdif));

            if (newpos != new Vector3(-1, -1, -1))
            {
                from.XPos = newpos.X;
                from.YPos = newpos.Y;
                from.ZPos = newpos.Z;
                UpdateActorEdit();
                UpdateForm();
            }

        }

        public float Distance3D(Vector3 v1, Vector3 v2)
        {
            
            float result = 0;
            double part1 = Math.Pow((v2.X - v1.X), 2);
            double part2 = Math.Pow((v2.Y - v1.Y), 2);
            double part3 = Math.Pow((v2.Z - v1.Z), 2);
            double underRadical = part1 + part2 + part3;
            result = (float)Math.Sqrt(underRadical);
            return result;
        }

        private void toolStripDropDownButton1_Click(object sender, EventArgs e)
        {

        }

        private void AdjustWidthComboBox2_DropDown(object sender, System.EventArgs e)
        {
            ComboBox senderComboBox = (ComboBox)sender;
            int width = senderComboBox.DropDownWidth;
            Graphics g = senderComboBox.CreateGraphics();
            Font font = senderComboBox.Font;
            int vertScrollBarWidth =
                (senderComboBox.Items.Count > senderComboBox.MaxDropDownItems)
                ? SystemInformation.VerticalScrollBarWidth : 0;

            int newWidth;
            foreach (ActorItem item in ((ComboBox)sender).Items)
            {
                string s = Convert.ToString(item.Text);

                newWidth = (int)g.MeasureString(s, font).Width
                    + vertScrollBarWidth;
                if (width < newWidth)
                {
                    width = newWidth;
                }
            }
            senderComboBox.DropDownWidth = width;
        }



        private void DatabaseButton_Click(object sender, EventArgs e)
        {
            string filter = "";
            byte target = 0;
            if (IsTransitionActor) {filter = "#Transitions"; target = 1; }
            else if (IsSpawnActor) { filter = "Spawn point"; target = 2; }

            MainForm.actorpick = IsTransitionActor ? MainForm._Transition_ : IsSpawnActor ? MainForm._Spawn_ : MainForm._Actor_;

            if (MainForm.reloaddatabase)
            {
                mainform.GenerateActorDatabase();
                MainForm.reloaddatabase = false;
            }

            if (MainForm.CurrentScene != null && MainForm.CurrentScene.Rooms.Count > 0)
            {
                if (MainForm.actordatabase == null)
                {
                    MainForm.actordatabase = new ActorDatabase(mainform, target, filter, Actors[ActorComboBox.SelectedIndex].Number, Actors[ActorComboBox.SelectedIndex].Variable);
                    MainForm.actordatabase.Show(mainform);
                }
                else
                {
                    MainForm.actordatabase.filter = filter;
                    MainForm.actordatabase.Go2();
                }


            }

            //ActorDatabase actordabase = new ActorDatabase(mainform, target, filter, Actors[ActorComboBox.SelectedIndex].Number, Actors[ActorComboBox.SelectedIndex].Variable);
            //actordabase.ShowDialog();
            
        }

        private void GenericTextbox_Leave(object sender, EventArgs e)
        {
                UpdateActorData();
        }

        private void ActorVariableListBox_Click(object sender, EventArgs e)
        {
                UpdateActorEdit();
        }

        private void ActorListBoxValue_ValueChanged(object sender, EventArgs e)
        {
               if (ActorVariableListBox.Items.Count > 0)
               {
                    ActorProperty_SetValue((uint)(ActorListBoxValue.Value));
               }
        }

        private void ActorProperty_SetValue(uint val)
        {
            if (ActorVariableListBox.Items.Count > 0)
            {
                ActorProperty prop = (ActorVariableListBox.Items[ActorVariableListBox.SelectedIndex] as ActorProperty);

                if (prop.Target == "ExtraData")
                    Actors[ActorComboBox.SelectedIndex].SetExtraDataPropertyValue(prop, val);
                else if (prop.Target == "Var")
                    Actors[ActorComboBox.SelectedIndex].Variable = (ushort)((Actors[ActorComboBox.SelectedIndex].Variable & (0xFFFF - prop.Mask)) | (val << prop.Position));
                else if (prop.Target == "XRot")
                    Actors[ActorComboBox.SelectedIndex].XRot = (short)(((ushort)Actors[ActorComboBox.SelectedIndex].XRot & (0xFFFF - prop.Mask)) | (val << prop.Position));
                else if (prop.Target == "YRot")
                    Actors[ActorComboBox.SelectedIndex].YRot = (short)(((ushort)Actors[ActorComboBox.SelectedIndex].YRot & (0xFFFF - prop.Mask)) | (val << prop.Position));
                else if (prop.Target == "ZRot")
                    Actors[ActorComboBox.SelectedIndex].ZRot = (short)(((ushort)Actors[ActorComboBox.SelectedIndex].ZRot & (0xFFFF - prop.Mask)) | (val << prop.Position));

                UpdateActorEdit();
            }
        }

        private void SetNumericUpDownValue(NumericUpDown control, decimal value)
        {
            if (control == null) throw new ArgumentNullException(nameof(control));
            var currentValueField = control.GetType().GetField("currentValue", BindingFlags.Instance | BindingFlags.NonPublic);
            if (currentValueField != null)
            {
                currentValueField.SetValue(control, value);
                control.Text = value.ToString();
            }
        }

        private void PresetDropdown_SelectionChangeCommitted(object sender, EventArgs e)
        {
            SongItem preset = PresetDropdown.SelectedItem as SongItem;
            if (ActorVariableListBox.Items.Count > 0 && preset != null && preset.Text != "Unknown")
            {
                ActorProperty_SetValue(Convert.ToUInt32(preset.Value));
            }
        }

        private void ActorCopyButton_Click(object sender, EventArgs e)
        {
            if (ActorComboBox.Items.Count <= 0) return;
            
            ZActor actor = Actors[ActorComboBox.SelectedIndex];

            var xml = new XElement("SOdata",
                new XElement("Position",
                new XAttribute("X", (int)actor.XPos),
                new XAttribute("Y", (int)actor.YPos),
                new XAttribute("Z", (int)actor.ZPos)
            ),
                 new XElement("Rotation",
                new XAttribute("X", actor.XRot),
                new XAttribute("Y", actor.YRot),
                new XAttribute("Z", actor.ZRot)
            ),
                new XElement("Number",actor.Number),
                new XElement("Variable", actor.Variable));

            string xmlString = xml.ToString();
            Clipboard.SetText("#SODATA#" + xmlString);
        }

        private void ActorPasteButton_Click(object sender, EventArgs e)
        {
            if (ActorComboBox.Items.Count <= 0) return;

            if (Clipboard.ContainsText())
            {
                mainform.StoreUndo((IsTransitionActor) ? 2 : (IsSpawnActor) ? 3 : 1);

                string xml = Clipboard.GetText();
                if (xml.Length < 8 || xml.Substring(0, 8) != "#SODATA#") return;
                var root = XElement.Parse(xml.Substring(8));

                var pos = root.Element("Position");
                if (pos != null)
                {
                    Actors[ActorComboBox.SelectedIndex].XPos = float.Parse(pos.Attribute("X").Value);
                    Actors[ActorComboBox.SelectedIndex].YPos = float.Parse(pos.Attribute("Y").Value);
                    Actors[ActorComboBox.SelectedIndex].ZPos = float.Parse(pos.Attribute("Z").Value);
                }
                var rot = root.Element("Rotation");
                if (rot != null)
                {
                    Actors[ActorComboBox.SelectedIndex].XRot = float.Parse(rot.Attribute("X").Value);
                    Actors[ActorComboBox.SelectedIndex].YRot = float.Parse(rot.Attribute("Y").Value);
                    Actors[ActorComboBox.SelectedIndex].ZRot = float.Parse(rot.Attribute("Z").Value);
                }
                var number = root.Element("Number");
                if (number != null) Actors[ActorComboBox.SelectedIndex].Number = ushort.Parse(number.Value);
                var variable = root.Element("Variable");
                if (variable != null) Actors[ActorComboBox.SelectedIndex].Variable = ushort.Parse(variable.Value);
                UpdateActorEdit(); 
            }
            
        }

        private void ActorVariableListBox_KeyDown(object sender, KeyEventArgs e)
        {
            UpdateActorEdit();
        }

        private void ActorPropertyBool_CheckedChanged(object sender, EventArgs e)
        {
            if (ActorVariableListBox.Items.Count > 0 && ActorListBoxValue.Maximum == 1)
            {
                ActorProperty_SetValue((ushort)(ActorPropertyBool.Checked ? 1 : 0));
            }
        }

        private static bool IsPathwayProperty(ActorProperty prop)
        {
            string name = prop.Name.ToLower();
            return name.Contains("path id") || name.Contains("pathway id");
        }

        private void ActorPropertyRenameFlag_Click(object sender, EventArgs e)
        {
            ActorProperty prop = (ActorVariableListBox.Items[ActorVariableListBox.SelectedIndex] as ActorProperty);
            int propvalue = Actors[ActorComboBox.SelectedIndex].GetPropertyValue(prop);

            bool isPathway = !prop.Name.ToLower().Contains("switch flag") && IsPathwayProperty(prop);
            var names = isPathway ? MainForm.CurrentScene.PathwayNames : MainForm.CurrentScene.SwitchFlagNames;
            string propertyName = isPathway ? "pathway ID" : "switch flag";
            names.TryGetValue(propvalue, out string name);

            using (PickString pickstring = new PickString("Set name of " + propertyName + " " + propvalue, name ?? ""))
            {
                if (pickstring.ShowDialog() == DialogResult.OK)
                {
                    names[propvalue] = pickstring.result;
                    ActorPropertyFlagName.Text = pickstring.result;
                }
            }

        }

    }

    public class ActorItem
    {
        public string Text { get; set; }
        public object Value { get; set; }

        public override string ToString()
        {
            return Text;
        }
    }

    public class ActorProperty
    {
        public string Name;
        public ushort Mask;
        public uint Max;
        public int Position;
        public string Target;
        public List<SongItem> DropdItems;
        public CheckBox Check;
        public bool Decimal;
        public int TargetOffset;
        public int TargetSize;

        public override string ToString()
        {
            return Name;
        }

        public ActorProperty()
        {
            DropdItems = new List<SongItem>();
        }

        public ActorProperty(ushort _Mask, string _Name, string _Target, bool _Decimal = false)
        {
            Name = _Name;
            Mask = _Mask;
            Target = _Target;
            Max = Mask;
            DropdItems = new List<SongItem>();
            Decimal = _Decimal;

            while (Max != 0 && (Max & 1) == 0)
            {
                Max = (ushort)(Max >> 1);
                Position += 1;
            }
        }


    }
}
