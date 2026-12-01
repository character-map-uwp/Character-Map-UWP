#pragma once
#include "pch.h"
#include "DWriteTextLayoutAnalysis.h"
#include "GsubTableReader.h"
#include "CompositionDeviceManager.h"
#include "ColrV1Svg.h"
#include "TypographyAnalyzer.h"
#include "Utils.h"

#include "DWriteNamedFontAxisValue.h"
#include "DWriteKnownFontAxisValues.h"
#include <shlwapi.h>
#pragma comment(lib, "shlwapi.lib")

using namespace Microsoft::WRL;
using namespace Windows::Foundation;
using namespace Windows::Foundation::Collections;
using namespace Platform;
using namespace CharacterMapCX;
using namespace Platform::Collections;
using namespace Windows::Storage;
using namespace Windows::Storage::Streams;
using namespace concurrency;


ComPtr<IDWriteFontSet> DirectWrite::CreateIDWriteFontSet(String^ path)
{
	if (path == nullptr || path->IsEmpty())
		return nullptr;

	try
	{
		ComPtr<IDWriteFactory7> factory;
		HRESULT hr = DWriteCreateFactory(DWRITE_FACTORY_TYPE_SHARED, __uuidof(IDWriteFactory7), &factory);
		if (FAILED(hr))
			return nullptr;

		ComPtr<IDWriteFontFile> fontFile;
		hr = factory->CreateFontFileReference(path->Data(), nullptr, &fontFile);
		if (FAILED(hr))
			return nullptr;

		BOOL isSupported = FALSE;
		DWRITE_FONT_FILE_TYPE fileType;
		DWRITE_FONT_FACE_TYPE faceType;
		UINT32 numberOfFaces = 0;
		hr = fontFile->Analyze(&isSupported, &fileType, &faceType, &numberOfFaces);
		if (FAILED(hr) || !isSupported || numberOfFaces == 0)
			return nullptr;

		ComPtr<IDWriteFontSetBuilder1> builder;
		hr = factory->CreateFontSetBuilder(&builder);
		if (FAILED(hr))
			return nullptr;

		for (UINT32 i = 0; i < numberOfFaces; ++i)
		{
			ComPtr<IDWriteFontFaceReference> faceRef;
			if (SUCCEEDED(factory->CreateFontFaceReference(fontFile.Get(), i, DWRITE_FONT_SIMULATIONS_NONE, &faceRef)))
				builder->AddFontFaceReference(faceRef.Get());
		}

		ComPtr<IDWriteFontSet> dwFontSet;
		hr = builder->CreateFontSet(&dwFontSet);
		if (FAILED(hr))
			return nullptr;

		return dwFontSet;
	}
	catch (...)
	{
		return nullptr;
	}
}

String^ DirectWrite::GetTagName(UINT32 tag)
{
	return GetTagName(GetFeatureTag(tag));
}

String^ DirectWrite::GetTagName(String^ tag)
{
	/* Variation Tags */
	if (tag == "wght") return "Weight";
	if (tag == "slnt") return "Slant";
	if (tag == "CONT") return "Contrast";
	if (tag == "MIDL") return "Midline";
	if (tag == "wdth") return "Width";

	/* Ligature & Contextual Features */
	if (tag == "liga") return "Standard Ligatures";
	if (tag == "dlig") return "Discretionary Ligatures";
	if (tag == "hlig") return "Historical Ligatures";
	if (tag == "clig") return "Contextual Ligatures";
	if (tag == "rlig") return "Required Ligatures";
	if (tag == "locl") return "Localized Forms";
	if (tag == "calt") return "Contextual Alternates";
	if (tag == "ccmp") return "Glyph Composition / Decomposition";

	/* OpenType feature Tags */
	/* Only a subset of common tags are identified here */
	/* TODO: Implement this better, including details of rendering 
	         properties for tags, like is it for single characters
			 or glyph runs, editable, etc.
    */
	if (tag == "aalt") return "Access All Alternates";
	if (tag == "abvf") return "Above-base Forms";
	if (tag == "abvm") return "Above-base Mark Positioning";
	if (tag == "abvs") return "Above-base Substitutions";
	if (tag == "afrc") return "Alternative Fractions";
	if (tag == "akhn") return "Akhand";
	if (tag == "apkn") return "Kerning for Alternate Proportional Widths";
	if (tag == "blwf") return "Below-base Forms";
	if (tag == "blwm") return "Below-base Mark Positioning";
	if (tag == "blws") return "Below-base Substitutions";
	if (tag == "c2pc") return "Petite Capitals From Capitals";
	if (tag == "c2sc") return "Small Capitals From Capitals";
	if (tag == "calt") return "Contextual Alternates";
	if (tag == "case") return "Case-sensitive Forms";
	if (tag == "ccmp") return "Glyph Composition / Decomposition";
	if (tag == "cfar") return "Conjunct Form After Ro";
	if (tag == "chws") return "Contextual Half-width Spacing";
	if (tag == "cjct") return "Conjunct Forms";
	if (tag == "clig") return "Contextual Ligatures";
	if (tag == "cpct") return "Centered CJK Punctuation";
	if (tag == "cpsp") return "Capital Spacing";
	if (tag == "cswh") return "Contextual Swash";
	if (tag == "curs") return "Cursive Positioning";
	if (tag == "dist") return "Distances";
	if (tag == "dlig") return "Discretionary Ligatures";
	if (tag == "dnom") return "Denominators";
	if (tag == "dpng") return "Diphthongs";
	if (tag == "dtls") return "Dotless Forms";
	if (tag == "expt") return "Expert Forms";
	if (tag == "falt") return "Final Glyph on Line Alternates";
	if (tag == "fin2") return "Terminal Forms #2";
	if (tag == "fin3") return "Terminal Forms #3";
	if (tag == "fina") return "Terminal Forms";
	if (tag == "flac") return "Flattened Accent Forms";
	if (tag == "frac") return "Fractions";
	if (tag == "fwid") return "Full Widths";
	if (tag == "half") return "Half Forms";
	if (tag == "haln") return "Halant Forms";
	if (tag == "halt") return "Alternate Half Widths";
	if (tag == "hist") return "Historical Forms";
	if (tag == "hkna") return "Horizontal Kana Alternates";
	if (tag == "hlig") return "Historical Ligatures";
	if (tag == "hngl") return "Hangul";
	if (tag == "hojo") return "Hojo Kanji Forms (JIS X 0212-1990 Kanji Forms)";
	if (tag == "hwid") return "Half Widths";
	if (tag == "init") return "Initial Forms";
	if (tag == "isol") return "Isolated Forms";
	if (tag == "ital") return "Italics";
	if (tag == "jalt") return "Justification Alternates";
	if (tag == "jp78") return "JIS78 Forms";
	if (tag == "jp83") return "JIS83 Forms";
	if (tag == "jp90") return "JIS90 Forms";
	if (tag == "jp04") return "JIS2004 Forms";
	if (tag == "kern") return "Kerning";
	if (tag == "lfbd") return "Left Bounds";
	if (tag == "liga") return "Standard Ligatures";
	if (tag == "ljmo") return "Leading Jamo Forms";
	if (tag == "lnum") return "Lining Figures";
	if (tag == "locl") return "Localized Forms";
	if (tag == "ltra") return "Left-to-right Alternates";
	if (tag == "ltrm") return "Left-to-right Mirrored Forms";
	if (tag == "mark") return "Mark Positioning";
	if (tag == "med2") return "Medial Forms #2";
	if (tag == "medi") return "Medial Forms";
	if (tag == "mgrk") return "Mathematical Greek";
	if (tag == "mkmk") return "Mark to Mark Positioning";
	if (tag == "mset") return "Mark Positioning via Substitution";
	if (tag == "nalt") return "Alternate Annotation Forms";
	if (tag == "nlck") return "NLC Kanji Forms";
	if (tag == "nukt") return "Nukta Forms";
	if (tag == "numr") return "Numerators";
	if (tag == "onum") return "Oldstyle Figures";
	if (tag == "opbd") return "Optical Bounds";
	if (tag == "opsz") return "Optical size";
	if (tag == "ordn") return "Ordinals";
	if (tag == "ornm") return "Ornaments";
	if (tag == "palt") return "Proportional Alternate Widths";
	if (tag == "pcap") return "Petite Capitals";
	if (tag == "pkna") return "Proportional Kana";
	if (tag == "pnum") return "Proportional Figures";
	if (tag == "pref") return "Pre-base Forms";
	if (tag == "pres") return "Pre-base Substitutions";
	if (tag == "pstf") return "Post-base Forms";
	if (tag == "psts") return "Post-base Substitutions";
	if (tag == "pwid") return "Proportional Widths";
	if (tag == "qwid") return "Quarter Widths";
	if (tag == "rand") return "Randomize";
	if (tag == "rclt") return "Required Contextual Alternates";
	if (tag == "rkrf") return "Rakar Forms";
	if (tag == "rlig") return "Required Ligatures";
	if (tag == "rphf") return "Reph Form";
	if (tag == "rtbd") return "Right Bounds";
	if (tag == "rtla") return "Right-to-left Alternates";
	if (tag == "rtlm") return "Right-to-left Mirrored Forms";
	if (tag == "ruby") return "Ruby Notation Forms";
	if (tag == "rvrn") return "Required Variation Alternates";
	if (tag == "salt") return "Stylistic Alternates";
	if (tag == "sinf") return "Scientific Inferiors";
	if (tag == "size") return "Optical size";
	if (tag == "smcp") return "Small Capitals";
	if (tag == "smpl") return "Simplified Forms";
	if (tag == "ssty") return "Math Script-style Alternates";
	if (tag == "stch") return "Stretching Glyph Decomposition";
	if (tag == "subs") return "Subscript";
	if (tag == "sups") return "Superscript";
	if (tag == "swsh") return "Swash";
	if (tag == "titl") return "Titling";
	if (tag == "tjmo") return "Trailing Jamo Forms";
	if (tag == "tnam") return "Traditional Name Forms";
	if (tag == "tnum") return "Tabular Figures";
	if (tag == "trad") return "Traditional Forms";
	if (tag == "twid") return "Third Widths";
	if (tag == "unic") return "Unicase";
	if (tag == "valt") return "Alternate Vertical Metrics";
	if (tag == "vapk") return "Kerning for Alternate Proportional Vertical Metrics";
	if (tag == "vatu") return "Vattu Variants";
	if (tag == "vchw") return "Vertical Contextual Half-width Spacing";
	if (tag == "vert") return "Vertical Alternates";
	if (tag == "vhal") return "Alternate Vertical Half Metrics";
	if (tag == "vjmo") return "Vowel Jamo Forms";
	if (tag == "vkna") return "Vertical Kana Alternates";
	if (tag == "vkrn") return "Vertical Kerning";
	if (tag == "vpal") return "Proportional Alternate Vertical Metrics";
	if (tag == "vrt2") return "Vertical Alternates and Rotation";
	if (tag == "vrtr") return "Vertical Alternates for Rotation";
	if (tag == "zero") return "Slashed Zero";

	if (tag != nullptr && tag->Length() >= 4)
	{
		auto d = tag->Data();
		if (d[0] == 'c' && d[1] == 'v')
			return "Character Variant " + d[2] + d[3];
		if (d[0] == 's' && d[1] == 's')
			return "Stylistic Set " + d[2] + d[3];
	}

	return tag;
}

String^ DirectWrite::GetFeatureName(UINT32 tag)
{
	return GetFeatureName(GetFeatureTag(tag));
}

String^ DirectWrite::GetFeatureName(String^ tag)
{
	return GetTagName(tag);
}

String^ DirectWrite::GetFeatureDescription(UINT32 tag)
{
	return GetFeatureDescription(GetFeatureTag(tag));
}

String^ DirectWrite::GetFeatureDescription(String^ tag)
{
	if (tag == "aalt") return "Only used by layout applications like InDesign to show/access the alternate characters.";
	if (tag == "dnom") return "Replaces default figures with denominator figures.";
	if (tag == "frac") return "Creating fractions can be complex, the results you see might not make any sense...";
	if (tag == "locl") return "These substitutes work in combination with language settings of the browser or system. So the effect might not be visible.";
	if (tag == "numr") return "Replaces default figures with numerator figures.";
	if (tag == "ordn") return "Replaces default alphabetic glyphs with the corresponding ordinal forms.";
	if (tag == "salt") return "Replaces default glyphs with stylistic alternate glyphs.";
	if (tag == "smcp") return "Turns lowercase characters into small capitals.";
	if (tag == "c2sc") return "Turns capital letters into small capitals.";
	if (tag == "c2pc") return "Turns capital letters into petite capitals.";
	if (tag == "pcap") return "Turns lowercase characters into petite capitals.";
	if (tag == "unic") return "Substitutes uppercase or lowercase glyphs with unicase forms.";
	if (tag == "titl") return "Replaces standard characters with forms designed for display and titling sizes.";
	if (tag == "swsh") return "Replaces default glyphs with swash glyphs.";
	if (tag == "cswh") return "Replaces default character glyphs with contextual swash glyphs.";
	if (tag == "calt") return "Substitutes alternate glyphs in specified contexts for better typography.";
	if (tag == "hist") return "Substitutes historical forms for standard glyphs.";
	if (tag == "onum") return "Replaces lining figures with numbers varying in height and alignment.";
	if (tag == "lnum") return "Replaces oldstyle figures with full-height lining figures.";
	if (tag == "pnum") return "Replaces tabular figures with proportional glyphs of varying widths.";
	if (tag == "tnum") return "Replaces proportional figures with fixed-width tabular figures.";
	if (tag == "zero") return "Substitutes slashed zero glyphs for default zero glyphs.";
	if (tag == "subs") return "Replaces default glyphs with subscript glyphs.";
	if (tag == "sups") return "Replaces default glyphs with superscript glyphs.";
	if (tag == "sinf") return "Replaces default glyphs with inferiors for chemical and mathematical formulas.";
	if (tag == "case") return "Shifts various punctuation marks up to align better with all-capital text.";
	if (tag == "ornm") return "Replaces default glyphs with ornamental forms.";
	if (tag == "nalt") return "Replaces default glyphs with circled, parenthesized, or boxed numbers/letters.";
	if (tag == "liga") return "Replaces character sequences with standard ligatures.";
	if (tag == "dlig") return "Replaces character sequences with discretionary ligatures.";
	if (tag == "hlig") return "Replaces character sequences with historical ligatures.";
	if (tag == "clig") return "Replaces character sequences with contextual ligatures.";
	if (tag == "rlig") return "Replaces character sequences with required ligatures.";
	if (tag == "kern") return "Adjusts spacing between specific glyph pairs for balanced typography.";
	if (tag == "cpsp") return "Adjusts inter-glyph spacing for all-capital text.";
	if (tag == "ccmp") return "Composes or decomposes glyphs for proper accent and diacritic rendering.";
	if (tag == "mark") return "Positions combining marks relative to base glyphs.";
	if (tag == "mkmk") return "Positions combining marks relative to other combining marks.";
	if (tag == "curs") return "Connects cursive script glyphs using entry and exit anchors.";
	if (tag == "half") return "Produces half forms of consonants in Indic scripts.";
	if (tag == "haln") return "Produces halant forms of consonants in Indic scripts.";
	if (tag == "vert") return "Transforms glyphs for vertical text layout.";
	if (tag == "vrt2") return "Replaces glyphs with rotated or vertical alternates for vertical layout.";
	if (tag == "mgrk") return "Replaces Greek letters with forms tailored for mathematical notation.";
	if (tag == "expt") return "Replaces standard Japanese forms with traditional expert forms.";
	if (tag == "ruby") return "Selects glyphs designed for small ruby annotations in East Asian text.";
	if (tag == "hkna") return "Substitutes kana glyphs designed specifically for horizontal writing.";
	if (tag == "vkna") return "Substitutes kana glyphs designed specifically for vertical writing.";
	if (tag == "fwid") return "Replaces glyphs with full-width (em-square) forms.";
	if (tag == "hwid") return "Replaces glyphs with half-width forms.";
	if (tag == "pwid") return "Replaces uniform-width glyphs with proportional-width forms.";
	if (tag == "twid") return "Replaces glyphs with third-width forms.";
	if (tag == "qwid") return "Replaces glyphs with quarter-width forms.";
	if (tag == "halt") return "Repositions glyphs to fit half-width metrics.";
	if (tag == "palt") return "Repositions glyphs to proportional-width metrics.";
	if (tag == "jp78") return "Replaces default Japanese glyphs with JIS C 6226-1978 forms.";
	if (tag == "jp83") return "Replaces default Japanese glyphs with JIS X 0208-1983 forms.";
	if (tag == "jp90") return "Replaces default Japanese glyphs with JIS X 0208-1990 forms.";
	if (tag == "jp04") return "Replaces default Japanese glyphs with JIS X 0213:2004 forms.";
	if (tag == "nlck") return "Replaces glyphs with National Language Council (NLC) kanji forms.";
	if (tag == "hojo") return "Replaces glyphs with JIS X 0212-1990 (Hojo) kanji forms.";
	if (tag == "smpl") return "Replaces traditional Chinese characters with simplified forms.";
	if (tag == "trad") return "Replaces simplified Chinese characters with traditional forms.";
	if (tag == "tnam") return "Replaces characters with traditional forms used in Japanese personal names.";
	if (tag == "afrc") return "Replaces figures separated by a slash with stacked (nut) fractions.";
	if (tag == "init") return "Replaces glyphs with initial forms at the start of a word.";
	if (tag == "medi") return "Replaces glyphs with medial forms in the middle of a word.";
	if (tag == "fina") return "Replaces glyphs with final forms at the end of a word.";
	if (tag == "isol") return "Replaces glyphs with isolated forms when standing alone.";
	if (tag == "dist") return "Adjusts horizontal spacing between glyphs in complex scripts.";
	if (tag == "abvm") return "Positions marks above base glyphs.";
	if (tag == "blwm") return "Positions marks below base glyphs.";
	if (tag == "abvs") return "Substitutes ligatures for above-base marks and base glyphs.";
	if (tag == "blws") return "Substitutes ligatures for below-base marks and base glyphs.";
	if (tag == "psts") return "Substitutes ligatures for post-base forms and base glyphs.";
	if (tag == "pres") return "Substitutes ligatures for pre-base forms and base glyphs.";
	if (tag == "akhn") return "Produces mandatory akhand ligatures in Indic scripts.";
	if (tag == "rphf") return "Produces the reph form for initial Ra in Indic scripts.";
	if (tag == "rkrf") return "Produces rakar forms for Ra in Indic scripts.";
	if (tag == "pref") return "Produces pre-base forms in Indic scripts.";
	if (tag == "cjct") return "Produces conjunct forms of consonant clusters in Indic scripts.";
	if (tag == "vatu") return "Produces vattu variants in Indic scripts.";
	if (tag == "nukt") return "Produces nukta forms in Indic scripts.";
	if (tag == "rclt") return "Applies required contextual alternates for script shaping.";
	if (tag == "rvrn") return "Applies required glyph substitutions for variable font design axes.";
	if (tag == "rand") return "Randomly selects alternate glyphs to create a hand-crafted look.";
	if (tag == "pstf") return "Produces post-base forms in Indic scripts.";
	if (tag == "blwf") return "Produces below-base forms in Indic scripts.";
	if (tag == "abvf") return "Produces above-base forms in Indic scripts.";
	if (tag == "cfar") return "Produces conjunct forms following Ro in Khmer.";
	if (tag == "med2") return "Applies alternate medial forms in Syriac.";
	if (tag == "fin2") return "Applies alternate terminal forms in Syriac.";
	if (tag == "fin3") return "Applies alternate terminal forms in Syriac.";
	if (tag == "stch") return "Decomposes stretching glyphs such as Syriac abbreviation marks.";
	if (tag == "ltra") return "Applies alternate glyphs for left-to-right text.";
	if (tag == "ltrm") return "Applies mirrored glyphs for left-to-right text.";
	if (tag == "rtla") return "Applies alternate glyphs for right-to-left text.";
	if (tag == "rtlm") return "Applies mirrored glyphs for right-to-left text.";

	if (tag != nullptr && tag->Length() >= 4)
	{
		auto d = tag->Data();
		if (d[0] == 'c' && d[1] == 'v')
			return "Replaces default glyphs with character variant " + d[2] + d[3] + " forms.";
		if (d[0] == 's' && d[1] == 's')
			return "Replaces default glyphs with stylistic set " + d[2] + d[3] + " variants.";
	}

	return "";
}

/// <summary>
/// Opposite of DWRITE_MAKE_OPENTYPE_TAG, returns String
/// representation of OpenType tag.
/// </summary>
String^ DirectWrite::GetFeatureTag(UINT32 value)
{
	return GetOpenTypeFeatureTag(value);
}

IMapView<UINT32, UINT32>^ DirectWrite::GetSupportedTypography(DWriteFontFace^ canvasFontFace)
{
	ComPtr<IDWriteFontFaceReference> faceRef = canvasFontFace->GetReference();
	return GetSupportedTypography(faceRef);
}

IMapView<UINT32, UINT32>^ DirectWrite::GetSupportedTypography(ComPtr<IDWriteFontFaceReference> faceRef)
{
	// https://docs.microsoft.com/en-us/typography/opentype/spec/gsub
	// https://docs.microsoft.com/en-us/typography/opentype/spec/gpos
	// https://docs.microsoft.com/en-us/typography/opentype/spec/chapter2#flTbl

	Map<UINT32, UINT32>^ map = ref new Map<UINT32, UINT32>();

	ComPtr<IDWriteFontFace3> f3;
	if (FAILED(faceRef->CreateFontFace(&f3)) || f3 == nullptr)
		return map->GetView();

	ComPtr<IDWriteFontFace5> face;
	if (FAILED(f3.As(&face)) || face == nullptr)
		return map->GetView();

	auto mergeFeatureList = [&map](const void* data, UINT32 size, bool scanAlternates)
	{
		const BYTE* bytes = static_cast<const BYTE*>(data);
		if (bytes == nullptr || size < 10)
			return;

		auto readU16 = [bytes, size](size_t offset, uint16& out) -> bool
		{
			if (offset + 2 > size)
				return false;
			out = (static_cast<uint16>(bytes[offset]) << 8) | static_cast<uint16>(bytes[offset + 1]);
			return true;
		};

		auto readU32 = [bytes, size](size_t offset, uint32& out) -> bool
		{
			if (offset + 4 > size)
				return false;
			out = (static_cast<uint32>(bytes[offset]) << 24) |
				(static_cast<uint32>(bytes[offset + 1]) << 16) |
				(static_cast<uint32>(bytes[offset + 2]) << 8) |
				static_cast<uint32>(bytes[offset + 3]);
			return true;
		};

		uint16 featureOffset = 0, lookupListOffset = 0;
		if (!readU16(6, featureOffset) || !readU16(8, lookupListOffset))
			return;

		if (featureOffset == 0 || static_cast<size_t>(featureOffset) + 2 > size)
			return;

		uint16 lookupCount = 0;
		if (scanAlternates && lookupListOffset > 0)
			readU16(lookupListOffset, lookupCount);

		std::vector<uint32> lookupMaxParam(lookupCount, 0);

		auto getLookupMaxParam = [&](uint16 lookupIndex) -> uint32
		{
			if (!scanAlternates || lookupListOffset == 0 || lookupIndex >= lookupCount)
				return 1;

			if (lookupMaxParam[lookupIndex] != 0)
				return lookupMaxParam[lookupIndex];

			uint32 maxParam = 1;
			uint16 lookupRelOffset = 0;
			if (readU16(static_cast<size_t>(lookupListOffset) + 2 + static_cast<size_t>(lookupIndex) * 2, lookupRelOffset))
			{
				size_t lookupTableOffset = static_cast<size_t>(lookupListOffset) + lookupRelOffset;
				uint16 lookupType = 0, subTableCount = 0;
				if (readU16(lookupTableOffset, lookupType) && readU16(lookupTableOffset + 4, subTableCount))
				{
					for (uint16 s = 0; s < subTableCount; ++s)
					{
						uint16 subRelOffset = 0;
						if (!readU16(lookupTableOffset + 6 + static_cast<size_t>(s) * 2, subRelOffset))
							break;

						size_t effOffset = lookupTableOffset + subRelOffset;
						uint16 effType = lookupType;

						// Extension Substitution Subtable Format 1 (LookupType 7)
						if (effType == 7)
						{
							uint16 extFormat = 0, extType = 0;
							uint32 extRelOffset = 0;
							if (readU16(effOffset, extFormat) && extFormat == 1 &&
								readU16(effOffset + 2, extType) &&
								readU32(effOffset + 4, extRelOffset))
							{
								effType = extType;
								effOffset = effOffset + extRelOffset;
							}
							else
								continue;
						}

						// Alternate Substitution Subtable Format 1 (LookupType 3)
						if (effType == 3)
						{
							uint16 substFormat = 0, altSetCount = 0;
							if (readU16(effOffset, substFormat) && substFormat == 1 &&
								readU16(effOffset + 4, altSetCount))
							{
								for (uint16 a = 0; a < altSetCount; ++a)
								{
									uint16 altSetRel = 0;
									if (!readU16(effOffset + 6 + static_cast<size_t>(a) * 2, altSetRel))
										break;

									uint16 glyphCount = 0;
									if (readU16(effOffset + altSetRel, glyphCount) && glyphCount > maxParam)
										maxParam = glyphCount;
								}
							}
						}
					}
				}
			}

			lookupMaxParam[lookupIndex] = maxParam;
			return maxParam;
		};

		uint16 featureCount = 0;
		if (!readU16(featureOffset, featureCount))
			return;

		size_t recordsStart = static_cast<size_t>(featureOffset) + 2;

		for (uint16 i = 0; i < featureCount; ++i)
		{
			size_t recOffset = recordsStart + static_cast<size_t>(i) * 6;
			if (recOffset + 6 > size)
				break;

			BYTE c0 = bytes[recOffset];
			BYTE c1 = bytes[recOffset + 1];
			BYTE c2 = bytes[recOffset + 2];
			BYTE c3 = bytes[recOffset + 3];

			// Skip design-time features
			if (c0 == 'z' && c1 == '0')
				continue;

			uint32 featureMaxParam = 1;
			if (scanAlternates)
			{
				uint16 featTableRel = 0;
				if (readU16(recOffset + 4, featTableRel))
				{
					size_t featTableOffset = static_cast<size_t>(featureOffset) + featTableRel;
					uint16 lookupIndexCount = 0;
					if (readU16(featTableOffset + 2, lookupIndexCount))
					{
						for (uint16 k = 0; k < lookupIndexCount; ++k)
						{
							uint16 lookupIdx = 0;
							if (!readU16(featTableOffset + 4 + static_cast<size_t>(k) * 2, lookupIdx))
								break;

							uint32 lp = getLookupMaxParam(lookupIdx);
							if (lp > featureMaxParam)
								featureMaxParam = lp;
						}
					}
				}
			}

			uint32 dwriteTag = DWRITE_MAKE_OPENTYPE_TAG(c0, c1, c2, c3);
			if (!map->HasKey(dwriteTag))
				map->Insert(dwriteTag, featureMaxParam);
			else if (featureMaxParam > map->Lookup(dwriteTag))
				map->Insert(dwriteTag, featureMaxParam);
		}
	};

	const void* tableData = nullptr;
	UINT32 tableSize = 0;
	BOOL exists = FALSE;
	void* context = nullptr;

	// 1. GSUB (Glyph Substitution) features + exact max alternate counts
	face->TryGetFontTable(DWRITE_MAKE_OPENTYPE_TAG('G', 'S', 'U', 'B'), &tableData, &tableSize, &context, &exists);
	if (exists)
	{
		mergeFeatureList(tableData, tableSize, true);
		face->ReleaseFontTable(context);
	}

	// 2. GPOS (Glyph Positioning) features (kern, cpsp, mark, mkmk, curs, dist, etc.)
	tableData = nullptr; tableSize = 0; exists = FALSE; context = nullptr;
	face->TryGetFontTable(DWRITE_MAKE_OPENTYPE_TAG('G', 'P', 'O', 'S'), &tableData, &tableSize, &context, &exists);
	if (exists)
	{
		mergeFeatureList(tableData, tableSize, false);
		face->ReleaseFontTable(context);
	}

	// 3. Legacy TrueType 'kern' table (for fonts that provide kerning outside GPOS)
	if (!map->HasKey(DWRITE_FONT_FEATURE_TAG_KERNING))
	{
		tableData = nullptr; tableSize = 0; exists = FALSE; context = nullptr;
		face->TryGetFontTable(DWRITE_MAKE_OPENTYPE_TAG('k', 'e', 'r', 'n'), &tableData, &tableSize, &context, &exists);
		if (exists)
		{
			if (tableSize >= 4)
				map->Insert(DWRITE_FONT_FEATURE_TAG_KERNING, 1);
			face->ReleaseFontTable(context);
		}
	}

	return map->GetView();
}

IVectorView<DWriteLigatureFeature^>^ DirectWrite::GetLigatures(DWriteFontFace^ canvasFontFace)
{
	ComPtr<IDWriteFontFaceReference> faceRef = canvasFontFace->GetReference();
	return GetLigatures(faceRef);
}

IVectorView<DWriteLigatureFeature^>^ DirectWrite::GetLigatures(ComPtr<IDWriteFontFaceReference> faceRef)
{
	ComPtr<IDWriteFontFace3> f3;
	HRESULT hr = faceRef->CreateFontFace(&f3);
	if (FAILED(hr) || f3 == nullptr)
		return (ref new Vector<DWriteLigatureFeature^>())->GetView();

	ComPtr<IDWriteFontFace5> face;
	hr = f3.As(&face);
	if (FAILED(hr) || face == nullptr)
		return (ref new Vector<DWriteLigatureFeature^>())->GetView();

	const void* tableData;
	UINT32 tableSize;
	BOOL exists;
	void* context;
	face->TryGetFontTable(DWRITE_MAKE_OPENTYPE_TAG('G', 'S', 'U', 'B'), &tableData, &tableSize, &context, &exists);

	IVectorView<DWriteLigatureFeature^>^ list = nullptr;

	if (exists)
	{
		auto reader = ref new GsubTableReader(tableData, tableSize);
		list = reader->LigatureFeatures;
		delete reader;

		face->ReleaseFontTable(context);
	}
	else
	{
		list = (ref new Vector<DWriteLigatureFeature^>())->GetView();
	}

	return list;
}

IVectorView<DWriteOpenTypeFeatureGroup^>^ DirectWrite::GetOpenTypeFeatures(DWriteFontFace^ canvasFontFace)
{
	ComPtr<IDWriteFontFaceReference> faceRef = canvasFontFace->GetReference();
	return GetOpenTypeFeatures(faceRef);
}

IVectorView<DWriteOpenTypeFeatureGroup^>^ DirectWrite::GetOpenTypeFeatures(ComPtr<IDWriteFontFaceReference> faceRef)
{
	ComPtr<IDWriteFontFace3> f3;
	HRESULT hr = faceRef->CreateFontFace(&f3);
	if (FAILED(hr) || f3 == nullptr)
		return (ref new Vector<DWriteOpenTypeFeatureGroup^>())->GetView();

	ComPtr<IDWriteFontFace5> face;
	hr = f3.As(&face);
	if (FAILED(hr) || face == nullptr)
		return (ref new Vector<DWriteOpenTypeFeatureGroup^>())->GetView();

	const void* tableData;
	UINT32 tableSize;
	BOOL exists;
	void* context;
	face->TryGetFontTable(DWRITE_MAKE_OPENTYPE_TAG('G', 'S', 'U', 'B'), &tableData, &tableSize, &context, &exists);

	IVectorView<DWriteOpenTypeFeatureGroup^>^ list = nullptr;

	if (exists)
	{
		auto reader = ref new GsubTableReader(tableData, tableSize);
		list = reader->OpenTypeFeatures;
		delete reader;

		face->ReleaseFontTable(context);
	}
	else
	{
		list = (ref new Vector<DWriteOpenTypeFeatureGroup^>())->GetView();
	}

	return list;
}

bool DirectWrite::CheckTypographicFeature(
	DWriteFontFace^ fontFace,
	Platform::String^ text,
	DWriteTypographyFeatureName feature)
{
	return TypographyAnalyzer::CheckTypographicFeature(fontFace, text, feature);
}

IVectorView<DWriteTypographyFeatureName>^ DirectWrite::GetSupportedTypographicFeatures(
	DWriteFontFace^ fontFace,
	Platform::String^ text,
	IVectorView<DWriteTypographyFeatureName>^ features)
{
	return TypographyAnalyzer::GetSupportedTypographicFeatures(fontFace, text, features);
}

IVectorView<DWriteFontAxis^>^ DirectWrite::GetAxis(DWriteFontFace^ canvasFontFace)
{
	ComPtr<IDWriteFontFaceReference> faceRef = canvasFontFace->GetReference();
	return GetAxis(faceRef);
}

IVectorView<DWriteFontAxis^>^ DirectWrite::GetAxis(ComPtr<IDWriteFontFaceReference> faceRef)
{
    // 1. Get native DirectWrite resources
    ComPtr<IDWriteFontFace3> f3;
    ThrowIfFailed(faceRef->CreateFontFace(&f3));

    ComPtr<IDWriteFontFace5> face;
    ThrowIfFailed(f3.As(&face));

    ComPtr<IDWriteFontResource> resource;
    ThrowIfFailed(face->GetFontResource(&resource));

    // 2. Get axis data
    UINT32 axisCount = resource->GetFontAxisCount();
    UINT32 fontAxisCount = face->GetFontAxisValueCount();

    std::vector<DWRITE_FONT_AXIS_RANGE> ranges(axisCount);
    ThrowIfFailed(resource->GetFontAxisRanges(ranges.data(), axisCount));

    std::vector<DWRITE_FONT_AXIS_VALUE> defaults(axisCount);
    ThrowIfFailed(resource->GetDefaultFontAxisValues(defaults.data(), axisCount));

    std::vector<DWRITE_FONT_AXIS_VALUE> values;
    if (fontAxisCount > 0)
    {
        values.resize(fontAxisCount);
        ThrowIfFailed(face->GetFontAxisValues(values.data(), fontAxisCount));
    }

    // 3. Create list, matching by axisTag rather than by index
    Vector<DWriteFontAxis^>^ items = ref new Vector<DWriteFontAxis^>();
    for (UINT32 i = 0; i < axisCount; ++i)
    {
        auto attribute = resource->GetFontAxisAttributes(i);
        auto range = ranges[i];
        auto def = defaults[i];

        // Find a matching value by axisTag in the face values
        DWRITE_FONT_AXIS_VALUE chosen = def; // fallback to default
        for (UINT32 j = 0; j < values.size(); ++j)
        {
            if (values[j].axisTag == def.axisTag)
            {
                chosen = values[j];
                break;
            }
        }

        String^ name = "";
        if (attribute != DWRITE_FONT_AXIS_ATTRIBUTES_NONE)
        {
            ComPtr<IDWriteLocalizedStrings> strings;
            ThrowIfFailed(resource->GetAxisNames(i, &strings));
            name = GetLocaleString(strings, 0, nullptr);
        }

        auto item = ref new DWriteFontAxis(
            attribute,
            range,
            def,
            chosen,
            def.axisTag,
            name);

        items->Append(item);
    }

    return items->GetView();
}
IVectorView<DWriteKnownFontAxisValues^>^ DirectWrite::GetNamedAxisValues(DWriteFontFace^ face)
{
	ComPtr<IDWriteFontFaceReference> faceRef = face->GetReference();
	return GetNamedAxisValues(faceRef);
}

IVectorView<DWriteKnownFontAxisValues^>^ DirectWrite::GetNamedAxisValues(ComPtr<IDWriteFontFaceReference> faceRef)
{
	// 1. Get native DirectWrite resources
	ComPtr<IDWriteFontFace3> f3;
	faceRef->CreateFontFace(&f3);

	ComPtr<IDWriteFontFace5> face;
	f3.As(&face);

	ComPtr<IDWriteFontResource> resource;
	face->GetFontResource(&resource);

	// 2. Get axis data
	auto axisCount = resource->GetFontAxisCount();

	// 3. Create list
	Vector<DWriteKnownFontAxisValues^>^ items = ref new Vector<DWriteKnownFontAxisValues^>();
	for (int i = 0; i < axisCount; i++)
	{
		auto namedCount = resource->GetAxisValueNameCount(i);
		if (namedCount > 0)
		{
			// Get named instances for this axis
			Vector<DWriteNamedFontAxisValue^>^ instances = ref new Vector<DWriteNamedFontAxisValue^>();
			String^ name;
			for (int a = 0; a < namedCount; a++)
			{
				DWRITE_FONT_AXIS_RANGE range;
				ComPtr<IDWriteLocalizedStrings> strings;
				resource->GetAxisValueNames(i, a, &range, &strings);

				uint32 lgt;
				strings->GetStringLength(0, &lgt);
				lgt += 1;
				std::vector<wchar_t> buffer(lgt);
				strings->GetString(0, buffer.data(), lgt);
				name = ref new String(buffer.data());

				instances->Append(ref new DWriteNamedFontAxisValue(range, GetFeatureTag(range.axisTag), name));
			}

			items->Append(ref new DWriteKnownFontAxisValues(GetTagName(instances->GetAt(0)->Tag), instances->GetView()));
		}
	}

	return items->GetView();
}

DWriteFontSet^ DirectWrite::GetFonts(Uri^ uri, ComPtr<IDWriteFactory7> fac)
{
	ComPtr<IDWriteFontSet> dwFontSet = CreateIDWriteFontSet(uri->Path);
	if (!dwFontSet)
		ThrowHR(E_INVALIDARG);

	ComPtr<IDWriteFontSet3> fontSet;
	dwFontSet.As(&fontSet);

	ComPtr<IDWriteFontCollection1> f1;
	ComPtr<IDWriteFontCollection3> f3;
	fac->CreateFontCollectionFromFontSet(fontSet.Get(), &f1);

	f1.As<IDWriteFontCollection3>(&f3);

	return GetFonts(f3);
}

IVectorView<DWriteFontSet^>^ DirectWrite::GetFonts(IVectorView<Uri^>^ uris, ComPtr<IDWriteFactory7> fac)
{
	Vector<DWriteFontSet^>^ fontSets = ref new Vector<DWriteFontSet^>();

	for (Uri^ uri : uris)
	{
		fontSets->Append(GetFonts(uri, fac));
	}

	return fontSets->GetView();
}

DWriteFontSet^ DirectWrite::GetFonts(ComPtr<IDWriteFontCollection3> fontSet)
{
	auto vec = ref new Vector<DWriteFontFamily^>();
	auto familyCount = fontSet->GetFontFamilyCount();

	for (uint32_t i = 0; i < familyCount; ++i)
	{
		ComPtr<IDWriteFontFamily2> family;
		fontSet->GetFontFamily(i, &family);

		if (family != nullptr)
		{
			auto dwriteFamily = ref new DWriteFontFamily(family);
			if (dwriteFamily->HasLocalFaces())
				vec->Append(dwriteFamily);
		}
	}

	return ref new DWriteFontSet(vec->GetView());
}

String^ DirectWrite::GetLocaleString(ComPtr<IDWriteLocalizedStrings> strings, int ls, wchar_t* locale)
{
	HRESULT hr = E_FAIL;
	UINT32 fidx = 0;
	BOOL exists = false;

	if (ls && locale != nullptr)
		hr = strings->FindLocaleName(locale, &fidx, &exists);

	if (!SUCCEEDED(hr) || !exists) // if the above find did not find a match, retry with US English
		hr = strings->FindLocaleName(L"en-us", &fidx, &exists);
	
	if (!SUCCEEDED(hr) || !exists) // if we fail again, use the first name
	{
		hr = NOERROR;
		fidx = 0;
	}

	// 3. Get FAMILY Locale string
	UINT32 length = 0;
	if (SUCCEEDED(hr))
		hr = strings->GetStringLength(fidx, &length);

	if (!SUCCEEDED(hr) || length == 0)
		return nullptr;

	constexpr UINT32 STACK_BUFFER_SIZE = 128;
	if (length < STACK_BUFFER_SIZE)
	{
		wchar_t stackBuf[STACK_BUFFER_SIZE];
		if (SUCCEEDED(strings->GetString(fidx, stackBuf, length + 1)))
			return ref new String(stackBuf, length);
		return nullptr;
	}

	wchar_t* name = new (std::nothrow) wchar_t[length + 1];
	if (name == nullptr)
		return nullptr;

	String^ str = nullptr;
	if (SUCCEEDED(strings->GetString(fidx, name, length + 1)))
		str = ref new String(name, length);

	delete[] name;
	return str;
}

Platform::String^ DirectWrite::GetFileName(DWriteFontFace^ fontFace)
{
	Platform::String^ name = nullptr;

	// 1. Acquire the underlying FontLoader used to create the font face
	ComPtr<IDWriteFontFaceReference> fontFaceRef = fontFace->GetReference();
	ComPtr<IDWriteFontFile> file;
	ComPtr<IDWriteFontFileLoader> loader;
	ComPtr<IDWriteLocalFontFileLoader> localLoader;
	ComPtr<IDWriteRemoteFontFileLoader> remoteLoader;
	uint32 keySize = 0;
	const void* refKey = nullptr;

	if (fontFaceRef->GetFontFile(&file) == S_OK
		&& file->GetLoader(&loader) == S_OK
		&& file->GetReferenceKey(&refKey, &keySize) == S_OK)
	{
		// 2. We can only get fileNames for fonts from the Local FontFileLoader.
		//    Remote fonts have no filenames and will return nullptr
		if (loader->QueryInterface<IDWriteLocalFontFileLoader>(&localLoader) == S_OK)
		{
			UINT filePathSize = 0;
			UINT filePathLength = 0;
			if (localLoader->GetFilePathLengthFromKey(refKey, keySize, &filePathLength) == S_OK)
			{
				wchar_t* namebuffer = new (std::nothrow) wchar_t[filePathLength + 1];
				if (localLoader->GetFilePathFromKey(refKey, keySize, namebuffer, filePathLength + 1) == S_OK)
					name = ref new Platform::String(namebuffer);

				delete[] namebuffer;
			}
		}
	}

	return name;
}

bool DirectWrite::HasValidFonts(StorageFile^ file)
{
	if (file == nullptr)
		return false;

	auto dwFontSet = CreateIDWriteFontSet(file->Path);
	if (!dwFontSet || dwFontSet->GetFontCount() == 0)
		return false;

	bool valid = false;

	try
	{
		ComPtr<IDWriteStringList> names;
		if (SUCCEEDED(dwFontSet->GetPropertyValues(
			DWRITE_FONT_PROPERTY_ID_WIN32_FAMILY_NAME,
			&names)) && names && names->GetCount() > 0)
		{
			UINT32 nameLength = 0;
			if (SUCCEEDED(names->GetStringLength(0, &nameLength)))
				valid = nameLength > 0;
		}
	}
	catch (...)
	{
		valid = false;
	}

	return valid;
}

bool DirectWrite::IsFontLocal(DWriteFontFace^ fontFace)
{
	ComPtr<IDWriteFontFile> file;
	ComPtr<IDWriteFontFileLoader> loader;
	const void* refKey = nullptr;
	uint32 size = 0;

	return (fontFace->GetReference()->GetFontFile(&file) == S_OK
		&& file->GetLoader(&loader) == S_OK
		&& file->GetReferenceKey(&refKey, &size) == S_OK
		&& IsLocalFont(loader, refKey, size));
}

bool DirectWrite::IsLocalFont(ComPtr<IDWriteFontFileLoader> loader, const void* refKey, uint32 size)
{
	ComPtr<IDWriteRemoteFontFileLoader> remoteLoader;
	if (loader->QueryInterface<IDWriteRemoteFontFileLoader>(&remoteLoader) == S_OK)
	{
		DWRITE_LOCALITY loc;
		if (remoteLoader->GetLocalityFromKey(refKey, size, &loc) == S_OK)
			return loc == DWRITE_LOCALITY::DWRITE_LOCALITY_LOCAL;
	}

	return true;
}

IAsyncOperation<bool>^ DirectWrite::SaveFontStreamAsync(ComPtr<IDWriteFontFileStream> fileStream, IOutputStream^ stream)
{
	return create_async([fileStream, stream]
		{
			uint64 fileSize = 0;
			if (fileStream == nullptr || stream == nullptr || FAILED(fileStream->GetFileSize(&fileSize)) || fileSize == 0)
				return task_from_result(false);

			// 1. Copy stream to byte array
			void* context = nullptr;
			const void* fragment = nullptr;
			if (FAILED(fileStream->ReadFileFragment(&fragment, 0, fileSize, &context)) || fragment == nullptr)
				return task_from_result(false);

			auto b = (byte*)fragment;

			// 2. Write the byte array to stream.
			DataWriter^ w = ref new DataWriter(stream);
			w->WriteBytes(Platform::ArrayReference<BYTE>(b, static_cast<unsigned int>(fileSize)));

			return create_task(w->StoreAsync()).then([w, fileStream, context](unsigned int bytesStored)
				{
					fileStream->ReleaseFileFragment(context);
					return create_task(w->FlushAsync()).then([w, bytesStored](bool flushed)
						{
							w->DetachStream();
							delete w;
							return bytesStored > 0 && flushed;
						}, task_continuation_context::use_arbitrary());
				}, task_continuation_context::use_arbitrary());
		});
}

IAsyncOperation<bool>^ DirectWrite::WriteToStreamAsync(DWriteFontFace^ fontFace, IOutputStream^ stream)
{
	// 1. Acquire the underlying FontLoader used to create the CanvasFontFace
	ComPtr<IDWriteFontFaceReference> fontFaceRef = fontFace->GetReference();
	ComPtr<IDWriteFontFile> file;
	ComPtr<IDWriteFontFileLoader> loader;
	ComPtr<IDWriteRemoteFontFileLoader> remoteLoader;
	ComPtr<IDWriteFontFileStream> fileStream;

	const void* refKey = nullptr;
	uint32 size = 0;

	if (fontFaceRef->GetFontFile(&file) == S_OK
		&& file->GetLoader(&loader) == S_OK
		&& file->GetReferenceKey(&refKey, &size) == S_OK
		&& IsLocalFont(loader, refKey, size)
		&& loader->CreateStreamFromKey(refKey, size, &fileStream) == S_OK)
	{
		return SaveFontStreamAsync(fileStream, stream);
	}

	return create_async([] { return task_from_result(false); });
}

IBuffer^ DirectWrite::GetImageDataBuffer(DWriteFontFace^ fontFace, UINT32 pixelsPerEm, UINT unicodeIndex, GlyphImageFormat format)
{
	// 1. Get font reference
	ComPtr<IDWriteFontFace3> face = fontFace->GetFontFace();
	ComPtr<IDWriteFontFace5> face5;
	face.As(&face5);

	// 2. Get index of glyph inside the font
	UINT16 idx = 0;
	auto arr = new UINT[1];
	arr[0] = unicodeIndex;
	auto hr3 = face5->GetGlyphIndices(arr, 1, &idx);
	delete[] arr;

	// 3. Get the actual image data
	DWRITE_GLYPH_IMAGE_DATA data;
	void* context;
	auto formats = face5->GetGlyphImageData(idx, pixelsPerEm, static_cast<DWRITE_GLYPH_IMAGE_FORMATS>(format), &data, &context);

	// 4. Write image data to a WinRT buffer
	auto b = (byte*)data.imageData;
	DataWriter^ writer = ref new DataWriter();
	writer->WriteBytes(Platform::ArrayReference<BYTE>(b, data.imageDataSize));
	IBuffer^ buffer = writer->DetachBuffer();

	// 5. Cleanup
	face5->ReleaseGlyphImageData(context);
	delete writer;

	// 6. Return buffer
	return buffer;
}

IBuffer^ DirectWrite::GetGlyphImageDataBuffer(DWriteFontFace^ fontFace, UINT32 pixelsPerEm, UINT16 glyphIndex, GlyphImageFormat format)
{
	ComPtr<IDWriteFontFace3> face = fontFace->GetFontFace();
	ComPtr<IDWriteFontFace5> face5;
	face.As(&face5);

	DWRITE_GLYPH_IMAGE_DATA data;
	void* context;
	auto formats = face5->GetGlyphImageData(glyphIndex, pixelsPerEm, static_cast<DWRITE_GLYPH_IMAGE_FORMATS>(format), &data, &context);

	auto b = (byte*)data.imageData;
	DataWriter^ writer = ref new DataWriter();
	writer->WriteBytes(Platform::ArrayReference<BYTE>(b, data.imageDataSize));
	IBuffer^ buffer = writer->DetachBuffer();

	face5->ReleaseGlyphImageData(context);
	delete writer;

	return buffer;
}

DWriteGlyphOutline^ DirectWrite::GetGlyphOutline(DWriteFontFace^ fontFace, UINT16 glyphIndex, float unitsPerEm)
{
	if (fontFace == nullptr || unitsPerEm <= 0.0f)
		return nullptr;

	auto rawFace = fontFace->GetFontFace();
	if (rawFace == nullptr)
		return nullptr;

	auto sink = Make<OutlineGeometrySink>();
	HRESULT hr = rawFace->GetGlyphRunOutline(
		unitsPerEm,
		&glyphIndex,
		nullptr,
		nullptr,
		1,
		FALSE,
		FALSE,
		sink.Get());

	if (FAILED(hr))
		return nullptr;

	Rect bounds = Rect::Empty;
	if (sink->MinX <= sink->MaxX && sink->MinY <= sink->MaxY)
	{
		bounds = Rect(sink->MinX, sink->MinY, sink->MaxX - sink->MinX, sink->MaxY - sink->MinY);
	}

	return ref new DWriteGlyphOutline(sink->Contours->GetView(), sink->PointOnCurve->GetView(), bounds);
}

IRandomAccessStream^ DirectWrite::GetGlyphPNGStream(DWriteFontFace^ fontFace, UINT16 glyphIndex, float size, Windows::UI::Color defaultColor, GlyphImageFormat preferredFormat)
{
	if (fontFace == nullptr || size <= 0.0f)
		return nullptr;

	auto rawFace = fontFace->GetFontFace();
	if (rawFace == nullptr)
		return nullptr;

	std::lock_guard<std::mutex> lock(CompositionDeviceManager::GetRenderMutex());

	ComPtr<ID2D1Device> d2dDevice = CompositionDeviceManager::GetD2DDevice();
	ComPtr<IDWriteFactory7> dwriteFactory = CompositionDeviceManager::GetDWriteFactory();
	if (d2dDevice == nullptr || dwriteFactory == nullptr)
		return nullptr;

	DWRITE_FONT_METRICS fontMetrics{};
	rawFace->GetMetrics(&fontMetrics);
	FLOAT designUnitsPerEm = fontMetrics.designUnitsPerEm > 0 ? static_cast<FLOAT>(fontMetrics.designUnitsPerEm) : 2048.0f;
	FLOAT emScale = size / designUnitsPerEm;

	INT32 designAdvance = 0;
	rawFace->GetDesignGlyphAdvances(1, &glyphIndex, &designAdvance, FALSE);
	FLOAT advance = designAdvance * emScale;

	DWRITE_GLYPH_RUN glyphRun{};
	glyphRun.fontFace = rawFace.Get();
	glyphRun.fontEmSize = size;
	glyphRun.glyphCount = 1;
	glyphRun.glyphIndices = &glyphIndex;
	glyphRun.glyphAdvances = &advance;
	glyphRun.glyphOffsets = nullptr;
	glyphRun.isSideways = FALSE;
	glyphRun.bidiLevel = 0;

	ScopedCommandList recorder(d2dDevice.Get());
	if (!recorder.IsValid())
		return nullptr;

	ComPtr<ID2D1SolidColorBrush> defaultBrush;
	HRESULT hr = recorder.Context->CreateSolidColorBrush(ToD2DColor(defaultColor), &defaultBrush);
	if (FAILED(hr))
		return nullptr;


	CompositionDeviceManager::DrawGlyphRunWithColorSupport(
		recorder.Context.Get(),
		dwriteFactory.Get(),
		D2D1::Point2F(0.0f, 0.0f),
		&glyphRun,
		defaultBrush.Get(),
		preferredFormat);

	if (FAILED(recorder.Finish()))
		return nullptr;

	D2D1_RECT_F inkBounds = recorder.GetBounds(D2D1::RectF(0.0f, 0.0f, size, size));

	UINT32 targetWidth = static_cast<UINT32>(size);
	UINT32 targetHeight = static_cast<UINT32>(size);
	if (targetWidth == 0) targetWidth = 512;
	if (targetHeight == 0) targetHeight = 512;

	return RasterizeCommandListToPNG(recorder.Context.Get(), recorder.CommandList.Get(), inkBounds, targetWidth, targetHeight, true);
}

IRandomAccessStream^ DirectWrite::GetCharacterPNGStream(
	DWriteFontFace^ fontFace,
	Platform::String^ text,
	float size,
	Windows::UI::Color defaultColor,
	GlyphImageFormat preferredColorFormat,
	IVectorView<UINT32>^ typographyFeatures)
{
	auto col = ref new DWriteTypographyCollection();
	if (typographyFeatures != nullptr)
	{
		for (unsigned int i = 0; i < typographyFeatures->Size; ++i)
			col->AddFeature(static_cast<DWriteTypographyFeatureName>(typographyFeatures->GetAt(i)), 1);
	}
	return GetCharacterPNGStream(fontFace, text, size, defaultColor, preferredColorFormat, col);
}

IRandomAccessStream^ DirectWrite::GetCharacterPNGStream(
	DWriteFontFace^ fontFace,
	Platform::String^ text,
	float size,
	Windows::UI::Color defaultColor,
	GlyphImageFormat preferredColorFormat,
	DWriteTypographyCollection^ typography)
{
	if (fontFace == nullptr || text == nullptr || text->Length() == 0 || size <= 0.0f)
		return nullptr;

	std::lock_guard<std::mutex> lock(CompositionDeviceManager::GetRenderMutex());

	ComPtr<ID2D1Device> d2dDevice = CompositionDeviceManager::GetD2DDevice();
	ComPtr<IDWriteFactory7> dwriteFactory = CompositionDeviceManager::GetDWriteFactory();
	if (d2dDevice == nullptr || dwriteFactory == nullptr)
		return nullptr;

	ComPtr<IDWriteTextLayout> textLayout = CreateTextLayout(dwriteFactory.Get(), fontFace, text, size, typography);
	if (textLayout == nullptr)
		return nullptr;

	ScopedCommandList recorder(d2dDevice.Get());
	if (!recorder.IsValid())
		return nullptr;

	ComPtr<ID2D1SolidColorBrush> defaultBrush;
	HRESULT hr = recorder.Context->CreateSolidColorBrush(ToD2DColor(defaultColor), &defaultBrush);
	if (FAILED(hr))
		return nullptr;

	auto renderer = Make<CustomColorTextRenderer>(
		recorder.Context.Get(),
		dwriteFactory.Get(),
		defaultBrush.Get(),
		preferredColorFormat,
		fontFace->GetFontFace().Get());

	textLayout->Draw(nullptr, renderer.Get(), 0.0f, 0.0f);

	if (FAILED(recorder.Finish()))
		return nullptr;

	D2D1_RECT_F fallbackBounds = D2D1::RectF(0, 0, 0, 0);
	DWRITE_TEXT_METRICS tm{};
	if (SUCCEEDED(textLayout->GetMetrics(&tm)))
	{
		fallbackBounds = D2D1::RectF(tm.left, tm.top, tm.left + tm.width, tm.top + tm.height);
	}

	D2D1_RECT_F inkBounds = recorder.GetBounds(fallbackBounds);
	if (inkBounds.right <= inkBounds.left || inkBounds.bottom <= inkBounds.top)
		return nullptr;

	UINT32 targetWidth = static_cast<UINT32>(size);
	UINT32 targetHeight = static_cast<UINT32>(size);
	if (targetWidth == 0) targetWidth = 512;
	if (targetHeight == 0) targetHeight = 512;

	return RasterizeCommandListToPNG(recorder.Context.Get(), recorder.CommandList.Get(), inkBounds, targetWidth, targetHeight, false);
}

Windows::UI::Xaml::Media::Imaging::WriteableBitmap^ DirectWrite::GetGlyphImage(
	DWriteFontFace^ fontFace,
	UINT16 glyphIndex,
	float size,
	Windows::UI::Color defaultColor,
	GlyphImageFormat preferredFormat)
{
	if (fontFace == nullptr || size <= 0.0f)
		return nullptr;

	auto rawFace = fontFace->GetFontFace();
	if (rawFace == nullptr)
		return nullptr;

	std::lock_guard<std::mutex> lock(CompositionDeviceManager::GetRenderMutex());

	ComPtr<ID2D1Device> d2dDevice = CompositionDeviceManager::GetD2DDevice();
	ComPtr<IDWriteFactory7> dwriteFactory = CompositionDeviceManager::GetDWriteFactory();
	if (d2dDevice == nullptr || dwriteFactory == nullptr)
		return nullptr;

	DWRITE_FONT_METRICS fontMetrics{};
	rawFace->GetMetrics(&fontMetrics);
	FLOAT designUnitsPerEm = fontMetrics.designUnitsPerEm > 0 ? static_cast<FLOAT>(fontMetrics.designUnitsPerEm) : 2048.0f;
	FLOAT emScale = size / designUnitsPerEm;

	INT32 designAdvance = 0;
	rawFace->GetDesignGlyphAdvances(1, &glyphIndex, &designAdvance, FALSE);
	FLOAT advance = designAdvance * emScale;

	DWRITE_GLYPH_RUN glyphRun{};
	glyphRun.fontFace = rawFace.Get();
	glyphRun.fontEmSize = size;
	glyphRun.glyphCount = 1;
	glyphRun.glyphIndices = &glyphIndex;
	glyphRun.glyphAdvances = &advance;
	glyphRun.glyphOffsets = nullptr;
	glyphRun.isSideways = FALSE;
	glyphRun.bidiLevel = 0;

	ScopedCommandList recorder(d2dDevice.Get());
	if (!recorder.IsValid())
		return nullptr;

	ComPtr<ID2D1SolidColorBrush> defaultBrush;
	HRESULT hr = recorder.Context->CreateSolidColorBrush(ToD2DColor(defaultColor), &defaultBrush);
	if (FAILED(hr))
		return nullptr;

	CompositionDeviceManager::DrawGlyphRunWithColorSupport(
		recorder.Context.Get(),
		dwriteFactory.Get(),
		D2D1::Point2F(0.0f, 0.0f),
		&glyphRun,
		defaultBrush.Get(),
		preferredFormat);

	if (FAILED(recorder.Finish()))
		return nullptr;

	D2D1_RECT_F inkBounds = recorder.GetBounds(D2D1::RectF(0.0f, 0.0f, size, size));

	UINT32 targetWidth = (std::max)(1u, static_cast<UINT32>(size * 2.0f));
	UINT32 targetHeight = targetWidth;

	return RasterizeCommandListToWriteableBitmap(recorder.Context.Get(), recorder.CommandList.Get(), inkBounds, targetWidth, targetHeight, false);
}

Windows::UI::Xaml::Media::Imaging::WriteableBitmap^ DirectWrite::GetCharacterImage(
	DWriteFontFace^ fontFace,
	Platform::String^ text,
	float size,
	Windows::UI::Color defaultColor,
	GlyphImageFormat preferredColorFormat,
	IVectorView<UINT32>^ typographyFeatures)
{
	if (fontFace == nullptr || text == nullptr || text->Length() == 0 || size <= 0.0f)
		return nullptr;

	std::lock_guard<std::mutex> lock(CompositionDeviceManager::GetRenderMutex());

	ComPtr<ID2D1Device> d2dDevice = CompositionDeviceManager::GetD2DDevice();
	ComPtr<IDWriteFactory7> dwriteFactory = CompositionDeviceManager::GetDWriteFactory();
	if (d2dDevice == nullptr || dwriteFactory == nullptr)
		return nullptr;

	ComPtr<IDWriteTextLayout> textLayout = CreateTextLayout(dwriteFactory.Get(), fontFace, text, size, typographyFeatures);
	if (textLayout == nullptr)
		return nullptr;

	ScopedCommandList recorder(d2dDevice.Get());
	if (!recorder.IsValid())
		return nullptr;

	ComPtr<ID2D1SolidColorBrush> defaultBrush;
	HRESULT hr = recorder.Context->CreateSolidColorBrush(ToD2DColor(defaultColor), &defaultBrush);
	if (FAILED(hr))
		return nullptr;

	auto renderer = Make<CustomColorTextRenderer>(
		recorder.Context.Get(),
		dwriteFactory.Get(),
		defaultBrush.Get(),
		preferredColorFormat,
		fontFace->GetFontFace().Get());
	textLayout->Draw(nullptr, renderer.Get(), 0.0f, 0.0f);

	if (FAILED(recorder.Finish()))
		return nullptr;

	D2D1_RECT_F fallbackBounds = D2D1::RectF(0, 0, 0, 0);
	DWRITE_TEXT_METRICS tm{};
	if (SUCCEEDED(textLayout->GetMetrics(&tm)))
	{
		fallbackBounds = D2D1::RectF(tm.left, tm.top, tm.left + tm.width, tm.top + tm.height);
	}

	D2D1_RECT_F inkBounds = recorder.GetBounds(fallbackBounds);
	if (inkBounds.right <= inkBounds.left || inkBounds.bottom <= inkBounds.top)
		return nullptr;

	UINT32 targetWidth = (std::max)(1u, static_cast<UINT32>(size * 2.0f));
	UINT32 targetHeight = targetWidth;

	return RasterizeCommandListToWriteableBitmap(recorder.Context.Get(), recorder.CommandList.Get(), inkBounds, targetWidth, targetHeight, false);
}

IRandomAccessStream^ DirectWrite::GetPNGStream(ComPtr<ID2D1Bitmap1> targetBitmap, UINT targetWidth, UINT targetHeight)
{
	auto memStream = ref new InMemoryRandomAccessStream();
	ComPtr<IStream> stream;
	auto hr = CreateStreamOverRandomAccessStream(reinterpret_cast<IUnknown*>(memStream), IID_PPV_ARGS(&stream));
	if (FAILED(hr))
		return nullptr;

	ComPtr<IWICImagingFactory2> wicFactory = CompositionDeviceManager::GetWICFactory();
	if (wicFactory == nullptr)
		return nullptr;

	ComPtr<ID2D1Device> d2dDevice = CompositionDeviceManager::GetD2DDevice();
	if (d2dDevice == nullptr)
		return nullptr;

	ComPtr<IWICImageEncoder> imageEncoder;
	hr = wicFactory->CreateImageEncoder(d2dDevice.Get(), &imageEncoder);
	if (FAILED(hr))
		return nullptr;

	ComPtr<IWICBitmapEncoder> encoder;
	hr = wicFactory->CreateEncoder(GUID_ContainerFormatPng, nullptr, &encoder);
	if (FAILED(hr))
		return nullptr;

	hr = encoder->Initialize(stream.Get(), WICBitmapEncoderNoCache);
	if (FAILED(hr))
		return nullptr;

	ComPtr<IWICBitmapFrameEncode> frameEncode;
	hr = encoder->CreateNewFrame(&frameEncode, nullptr);
	if (FAILED(hr))
		return nullptr;

	hr = frameEncode->Initialize(nullptr);
	if (FAILED(hr))
		return nullptr;

	hr = frameEncode->SetSize(targetWidth, targetHeight);
	if (FAILED(hr))
		return nullptr;

	WICPixelFormatGUID pixelFormat = GUID_WICPixelFormat32bppPBGRA;
	hr = frameEncode->SetPixelFormat(&pixelFormat);
	if (FAILED(hr))
		return nullptr;

	WICImageParameters imageParams{};
	imageParams.PixelFormat.format = DXGI_FORMAT_B8G8R8A8_UNORM;
	imageParams.PixelFormat.alphaMode = D2D1_ALPHA_MODE_PREMULTIPLIED;
	imageParams.DpiX = 96.0f;
	imageParams.DpiY = 96.0f;
	imageParams.Top = 0;
	imageParams.Left = 0;
	imageParams.PixelWidth = targetWidth;
	imageParams.PixelHeight = targetHeight;

	hr = imageEncoder->WriteFrame(targetBitmap.Get(), frameEncode.Get(), &imageParams);
	if (FAILED(hr))
		return nullptr;

	hr = frameEncode->Commit();
	if (FAILED(hr))
		return nullptr;

	hr = encoder->Commit();
	if (FAILED(hr))
		return nullptr;

	memStream->Seek(0);
	return memStream;
}

Platform::String^ DirectWrite::GetColrV1Svg(DWriteFontFace^ fontFace, UINT16 glyphIndex, Windows::UI::Color defaultColor)
{
	return ColrV1Svg::GetSvg(fontFace, glyphIndex, defaultColor);
}

Platform::String^ DirectWrite::FitSvgBounds(Platform::String^ svg, float emSize)
{
	if (svg == nullptr || svg->Length() == 0)
		return svg;

	std::lock_guard<std::mutex> lock(CompositionDeviceManager::GetRenderMutex());

	ComPtr<ID2D1Device> d2dDevice = CompositionDeviceManager::GetD2DDevice();
	if (d2dDevice == nullptr)
		return svg;

	std::wstring wsvg(svg->Data());
	std::string utf8Svg;
	int count = WideCharToMultiByte(CP_UTF8, 0, wsvg.c_str(), static_cast<int>(wsvg.length()), NULL, 0, NULL, NULL);
	if (count > 0)
	{
		utf8Svg.resize(count);
		WideCharToMultiByte(CP_UTF8, 0, wsvg.c_str(), static_cast<int>(wsvg.length()), &utf8Svg[0], count, NULL, NULL);
	}

	ComPtr<IStream> inStream;
	HRESULT hr = CreateStreamOnHGlobal(NULL, TRUE, &inStream);
	if (FAILED(hr))
		return svg;
	inStream->Write(utf8Svg.data(), static_cast<ULONG>(utf8Svg.size()), nullptr);
	LARGE_INTEGER inSeekPos{};
	inSeekPos.QuadPart = 0;
	inStream->Seek(inSeekPos, STREAM_SEEK_SET, nullptr);

	if (emSize <= 0.0f)
		emSize = 1024.0f;

	ScopedCommandList recorder(d2dDevice.Get());
	if (!recorder.IsValid())
		return svg;

	ComPtr<ID2D1DeviceContext5> d2dContext5;
	if (FAILED(recorder.Context.As(&d2dContext5)))
		return svg;

	ComPtr<ID2D1SvgDocument> svgDoc;
	hr = d2dContext5->CreateSvgDocument(inStream.Get(), D2D1::SizeF(emSize, emSize), &svgDoc);
	if (FAILED(hr))
		return svg;

	d2dContext5->DrawSvgDocument(svgDoc.Get());

	if (FAILED(recorder.Finish()))
		return svg;

	D2D1_RECT_F bounds = recorder.GetBounds();
	if ((bounds.right > bounds.left) && (bounds.bottom > bounds.top))
	{
		ComPtr<ID2D1SvgElement> root;
		svgDoc->GetRoot(&root);
		if (root != nullptr)
		{
			float vbLeft = bounds.left;
			float vbTop = bounds.top;
			float vbWidth = bounds.right - bounds.left;
			float vbHeight = bounds.bottom - bounds.top;

			UINT32 vbLen = 0;
			if (SUCCEEDED(root->GetAttributeValueLength(L"viewBox", D2D1_SVG_ATTRIBUTE_STRING_TYPE_SVG, &vbLen)) && vbLen > 0)
			{
				std::wstring origVbStr(vbLen + 1, L'\0');
				if (SUCCEEDED(root->GetAttributeValue(L"viewBox", D2D1_SVG_ATTRIBUTE_STRING_TYPE_SVG, &origVbStr[0], vbLen + 1)))
				{
					float ox = 0, oy = 0, ow = 0, oh = 0;
					if (swscanf_s(origVbStr.c_str(), L"%f %f %f %f", &ox, &oy, &ow, &oh) == 4 && ow > 0 && oh > 0)
					{
						float scaleX = emSize / ow;
						float scaleY = emSize / oh;
						vbLeft = ox + (bounds.left / scaleX);
						vbTop = oy + (bounds.top / scaleY);
						vbWidth = (bounds.right - bounds.left) / scaleX;
						vbHeight = (bounds.bottom - bounds.top) / scaleY;
					}
				}
			}

			wchar_t newVb[128];
			swprintf_s(newVb, L"%g %g %g %g", vbLeft, vbTop, vbWidth, vbHeight);
			root->SetAttributeValue(L"viewBox", D2D1_SVG_ATTRIBUTE_STRING_TYPE_SVG, newVb);
		}
	}

	ComPtr<IStream> outStream;
	hr = CreateStreamOnHGlobal(NULL, TRUE, &outStream);
	if (FAILED(hr))
		return svg;

	hr = svgDoc->Serialize(outStream.Get());
	if (FAILED(hr))
		return svg;

	STATSTG stat{};
	outStream->Stat(&stat, STATFLAG_NONAME);
	ULONG outSize = static_cast<ULONG>(stat.cbSize.QuadPart);
	if (outSize == 0)
		return svg;

	LARGE_INTEGER seekPos{};
	seekPos.QuadPart = 0;
	outStream->Seek(seekPos, STREAM_SEEK_SET, nullptr);

	std::string resultUtf8(outSize, '\0');
	ULONG bytesRead = 0;
	outStream->Read(&resultUtf8[0], outSize, &bytesRead);
	resultUtf8.resize(bytesRead);

	int wcount = MultiByteToWideChar(CP_UTF8, 0, resultUtf8.c_str(), static_cast<int>(resultUtf8.length()), NULL, 0);
	if (wcount > 0)
	{
		std::wstring resultW(wcount, L'\0');
		MultiByteToWideChar(CP_UTF8, 0, resultUtf8.c_str(), static_cast<int>(resultUtf8.length()), &resultW[0], wcount);
		return ref new Platform::String(resultW.c_str());
	}

	return svg;
}

