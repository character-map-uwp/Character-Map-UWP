#pragma once

#include <d2d1_2.h>
#include <d2d1_3.h>
#include <dwrite_3.h>
#include <collection.h>
#include "DWriteFontSet.h"
#include "DWriteFontAxis.h"
#include "DWriteFontFace.h"
#include "DWriteKnownFontAxisValues.h"

#include "DWriteLigature.h"
#include "DWriteOpenType.h"
#include "DWriteTypographyCollection.h"
#include "GlyphOutline.h"

using namespace Microsoft::WRL;
using namespace Windows::Foundation;
using namespace Windows::Foundation::Collections;
using namespace Platform;
using namespace Platform::Collections;
using namespace Windows::Storage;
using namespace Windows::Storage::Streams;
using namespace CharacterMapCX;

namespace CharacterMapCX
{
	[Windows::Foundation::Metadata::WebHostHidden]
	public ref class DirectWrite sealed
	{
	public:

		static IVectorView<DWriteFontAxis^>^ GetAxis(DWriteFontFace^ canvasFontFace);

		static IVectorView<DWriteKnownFontAxisValues^>^ GetNamedAxisValues(DWriteFontFace^ canvasFontFace);

		static String^ GetFeatureTag(UINT32 value);

		static String^ GetTagName(String^ tag);

		[Windows::Foundation::Metadata::DefaultOverload] // Avoid warnings
		static String^ GetTagName(UINT32 tag);

		static String^ GetFeatureName(String^ tag);

		[Windows::Foundation::Metadata::DefaultOverload] // Avoid warnings
		static String^ GetFeatureName(UINT32 tag);

		static String^ GetFeatureDescription(String^ tag);

		[Windows::Foundation::Metadata::DefaultOverload]
		static String^ GetFeatureDescription(UINT32 tag);

		/// <summary>
		/// Get a buffer representing an SVG or Bitmap image glyph. SVG glyphs may be compressed.
		/// </summary>
		static IBuffer^ GetImageDataBuffer(DWriteFontFace^ fontFace, UINT32 pixelsPerEm, UINT unicodeIndex, GlyphImageFormat format);
		static IBuffer^ GetGlyphImageDataBuffer(DWriteFontFace^ fontFace, UINT32 pixelsPerEm, UINT16 glyphIndex, GlyphImageFormat format);
		[Windows::Foundation::Metadata::DefaultOverload]
		static IRandomAccessStream^ GetGlyphPNGStream(DWriteFontFace^ fontFace, UINT16 glyphIndex, float size, Windows::UI::Color defaultColor, GlyphImageFormat preferredFormat);
		[Windows::Foundation::Metadata::DefaultOverload]
		static IRandomAccessStream^ GetCharacterPNGStream(DWriteFontFace^ fontFace, Platform::String^ text, float size, Windows::UI::Color defaultColor, GlyphImageFormat preferredFormat, Windows::Foundation::Collections::IVectorView<UINT32>^ typographyFeatures);
		static IRandomAccessStream^ GetCharacterPNGStream(DWriteFontFace^ fontFace, Platform::String^ text, float size, Windows::UI::Color defaultColor, GlyphImageFormat preferredFormat, DWriteTypographyCollection^ typography);
		[Windows::Foundation::Metadata::DefaultOverload]
		static Windows::UI::Xaml::Media::Imaging::WriteableBitmap^ GetGlyphImage(DWriteFontFace^ fontFace, UINT16 glyphIndex, float size, Windows::UI::Color defaultColor, GlyphImageFormat preferredFormat);
		static Windows::UI::Xaml::Media::Imaging::WriteableBitmap^ GetCharacterImage(DWriteFontFace^ fontFace, Platform::String^ text, float size, Windows::UI::Color defaultColor, GlyphImageFormat preferredFormat, Windows::Foundation::Collections::IVectorView<UINT32>^ typographyFeatures);
		static DWriteGlyphOutline^ GetGlyphOutline(DWriteFontFace^ fontFace, UINT16 glyphIndex, float unitsPerEm);

		/// <summary>
		/// Converts a COLRv1 glyph paint tree into a self-contained SVG document string.
		/// Returns nullptr if the font or glyph does not support COLRv1.
		/// </summary>
		static Platform::String^ GetColrV1Svg(DWriteFontFace^ fontFace, UINT16 glyphIndex, Windows::UI::Color defaultColor);

		/// <summary>
		/// Adjusts the bounds of an SVG string to tightly fit its rendered content using Direct2D SVG.
		/// </summary>
		static Platform::String^ FitSvgBounds(Platform::String^ svg, float emSize);

		/// <summary>
		/// Verifies if a font file actually contains a font(s) usable by the system.
		/// StorageFile needs to be in apps local storage due to permission restrictions.
		/// </summary>
		static bool HasValidFonts(StorageFile^ file);

		/// <summary>
		/// Verifies if a font is actually completely on a users system. Some cloud fonts may only be partially downloaded.
		/// </summary>
		static bool IsFontLocal(DWriteFontFace^ fontFace);

		/// <summary>
		/// Writes the underlying source file of a FontFace to a stream. 
		/// </summary>
		static IAsyncOperation<bool>^ WriteToStreamAsync(DWriteFontFace^ fontFace, IOutputStream^ stream);

		//static Platform::String^ GetFileName(CanvasFontFace^ fontFace);

		/// <summary>
		/// Attempts to get the source filename of a font. Will return NULL for cloud fonts.
		/// </summary>
		static Platform::String^ GetFileName(DWriteFontFace^ fontFace);

		static IMapView<UINT32, UINT32>^ GetSupportedTypography(DWriteFontFace^ fontFace);

		static IVectorView<DWriteLigatureFeature^>^ GetLigatures(DWriteFontFace^ fontFace);

		static IVectorView<DWriteOpenTypeFeatureGroup^>^ GetOpenTypeFeatures(DWriteFontFace^ fontFace);

		static bool CheckTypographicFeature(
			DWriteFontFace^ fontFace,
			Platform::String^ text,
			DWriteTypographyFeatureName feature);

		static Windows::Foundation::Collections::IVectorView<DWriteTypographyFeatureName>^ GetSupportedTypographicFeatures(
			DWriteFontFace^ fontFace,
			Platform::String^ text,
			Windows::Foundation::Collections::IVectorView<DWriteTypographyFeatureName>^ features);

	internal:
		static String^ GetLocaleString(ComPtr<IDWriteLocalizedStrings> strings, int ls, wchar_t* locale);

		static bool IsLocalFont(ComPtr<IDWriteFontFileLoader> loader, const void* refKey, uint32 size);

		static IVectorView<DWriteKnownFontAxisValues^>^ GetNamedAxisValues(ComPtr<IDWriteFontFaceReference> faceRef);

		static IVectorView<DWriteFontAxis^>^ GetAxis(ComPtr<IDWriteFontFaceReference> faceRef);

		static IMapView<UINT32, UINT32>^ GetSupportedTypography(ComPtr<IDWriteFontFaceReference> faceRef);

		static IVectorView<DWriteLigatureFeature^>^ GetLigatures(ComPtr<IDWriteFontFaceReference> faceRef);

		static IVectorView<DWriteOpenTypeFeatureGroup^>^ GetOpenTypeFeatures(ComPtr<IDWriteFontFaceReference> faceRef);

		//static __inline DWriteFontSet^ GetFonts(ComPtr<IDWriteFontSet3> fontSet);

		static ComPtr<IDWriteFontSet> DirectWrite::CreateIDWriteFontSet(String^ path);

		static DWriteFontSet^ GetFonts(ComPtr<IDWriteFontCollection3> fontSet);

		static DWriteFontSet^ GetFonts(Uri^ uri, ComPtr<IDWriteFactory7> fac);

		static IVectorView<DWriteFontSet^>^ GetFonts(IVectorView<Uri^>^ uris, ComPtr<IDWriteFactory7> fac);

		static IAsyncOperation<bool>^ SaveFontStreamAsync(ComPtr<IDWriteFontFileStream> fileStream, IOutputStream^ stream);

		static IRandomAccessStream^ GetPNGStream(ComPtr<ID2D1Bitmap1> targetBitmap, UINT targetWidth, UINT targetHeight);

	private:
		DirectWrite() { };

	};
}
