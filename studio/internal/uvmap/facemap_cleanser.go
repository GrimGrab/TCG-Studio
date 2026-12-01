package uvmap

// Cleanser spray (Cleanser_low, the Deodorant item). How to read and edit this: facemap.go.
// The label wraps once around the can: its middle is the front, both side edges meet at the back. The cap is five pieces
// (collar ring, nozzle cap and strip, two ring sides) that share one face, usually a plain colour.
func faceMapCleanser() Model {
	return faceMap(Model{Kind: "Cleanser", Mesh: "Cleanser_low", TextureSize: 2048, Icon: "mesh",
		Size:    [3]float64{0.801, 2.19, 0.801},
		Preview: []PreviewPart{{Mesh: "Cleanser_low", Texture: "main"}},
		Faces: []Face{
			{ID: "label", Label: "Label (all round, front in the middle)", Net: [4]float64{0, 0.9, 2.517, 1.786}},
			{ID: "top", Label: "Shoulder", Net: [4]float64{0.858, 0, 0.8, 0.8}},
			{ID: "bottom", Label: "Bottom", Net: [4]float64{0.858, 2.786, 0.8, 0.8}},
			{ID: "cap", Label: "Cap and nozzle", Net: [4]float64{1.758, 0.2, 0.5, 0.5}},
		}},
		[]Row{
			{Face: "label", Rect: [4]float64{12, 694, 1882, 2037}},
			{Face: "top", Rect: [4]float64{12, 44, 637, 668}},
			{Face: "bottom", Rect: [4]float64{661, 34, 1295, 668}},
			{Face: "cap", Part: "Nozzle strip", Rect: [4]float64{1279, 75, 1821, 197}},
			{Face: "cap", Part: "Collar top", Rect: [4]float64{1640, 204, 2034, 598}},
			{Face: "cap", Part: "Collar ring", Rect: [4]float64{1304, 352, 1620, 668}},
			{Face: "cap", Part: "Nozzle top", Rect: [4]float64{1721, 361, 1883, 520}},
			{Face: "cap", Part: "Collar side", Rect: [4]float64{1981, 792, 2044, 2054}},
			{Face: "cap", Part: "Ring side", Rect: [4]float64{1883, 963, 1977, 2059}},
		})
}
