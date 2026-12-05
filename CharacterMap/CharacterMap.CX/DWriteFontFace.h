#pragma once

#include <d2d1_2.h>
#include <d2d1_3.h>
#include <dwrite_3.h>
#include "ColorTextAnalyzer.h"
#include "DWriteProperties.h"
#include "OS2TableReader.h"
#include "DWriteUnicodeRange.h"
#include "GlyphAtlasManager.h"
#include <vector>
#include <algorithm>
#include <mutex>

using namespace Microsoft::WRL;
using namespace Windows::Foundation;
using namespace Windows::Foundation::Collections;
using namespace Platform;

namespace CharacterMapCX
{
	public ref class DWriteFontTableSession sealed
	{
	internal:
		DWriteFontTableSession(ComPtr<IDWriteFontFace3> face, UINT32 tag)
		{
			m_face = face;
			m_tag = tag;
			BOOL exists;
			HRESULT hr = face->TryGetFontTable(tag, &m_tableData, &m_tableSize, &m_context, &exists);
			if (FAILED(hr) || !exists)
			{
				m_tableData = nullptr;
				m_tableSize = 0;
				m_context = nullptr;
			}
		}

	public:
		virtual ~DWriteFontTableSession()
		{
			if (m_context != nullptr)
			{
				m_face->ReleaseFontTable(m_context);
				m_context = nullptr;
			}
			m_tableData = nullptr;
			m_tableSize = 0;
		}

		property bool Exists
		{
			bool get() { return m_tableData != nullptr; }
		}

		property unsigned int Size
		{
			unsigned int get() { return m_tableSize; }
		}

		Array<uint8>^ GetPart(unsigned int offset, unsigned int length)
		{
			if (m_tableData == nullptr || offset >= m_tableSize)
				return nullptr;

			unsigned int copyLength = length;
			if (offset + copyLength > m_tableSize)
				copyLength = m_tableSize - offset;

			auto arr = ref new Array<uint8>(copyLength);
			if (copyLength > 0)
				memcpy(arr->Data, (const uint8*)m_tableData + offset, copyLength);

			return arr;
		}

	private:
		ComPtr<IDWriteFontFace3> m_face;
		UINT32 m_tag;
		const void* m_tableData = nullptr;
		UINT32 m_tableSize = 0;
		void* m_context = nullptr;
	};







	[Windows::Foundation::Metadata::WebHostHidden]
	public ref class DWriteFontFace sealed
	{
	public:
		virtual ~DWriteFontFace()
		{
			ReleaseFontFace();
			ReleaseResources();
		}

		void ReleaseResources()
		{
			ComPtr<IDWriteFontFace3> oldFace;
			{
				std::lock_guard<std::mutex> lock(m_faceMutex);
				oldFace = m_face;
				m_fontResource = nullptr;
				m_face = nullptr;
			}

			if (oldFace != nullptr)
			{
				GlyphAtlasManager::EvictFontFace(oldFace.Get());
			}
		}

		void ReleaseFontFace()
		{
			ComPtr<IDWriteFontFace3> oldFace;
			{
				std::lock_guard<std::mutex> lock(m_faceMutex);
				oldFace = m_face;

				if (m_fontResource == nullptr && m_face != nullptr)
				{
					try
					{
						ComPtr<IDWriteFontFaceReference> ref;
						if (SUCCEEDED(m_face->GetFontFaceReference(&ref)))
							m_fontResource = ref;
					}
					catch (...) {}
				}

				m_face = nullptr;
			}

			if (oldFace != nullptr)
			{
				GlyphAtlasManager::EvictFontFace(oldFace.Get());
			}
		}

		property UINT32 GlyphCount
		{
			UINT32 get() { return GetFontFace()->GetGlyphCount(); }
		}

		property DWriteProperties^ Properties
		{
			DWriteProperties^ get() { return m_dwProperties; }
		}

		property bool IsVariant
		{
			bool get() { return m_isVariant; }
		}

		bool HasCharacter(UINT32 character)
		{
			if (m_face != nullptr)
				return m_face->HasCharacter(character);
			else
				return m_font->HasCharacter(character);
		}

		[Windows::Foundation::Metadata::DefaultOverload]
		IMapView<String^, String^>^ GetInformationalStrings(DWriteFontInformation fontInformation)
		{
			auto map = ref new Map<String^, String^>();
			ComPtr<IDWriteLocalizedStrings> localizedStrings;
			BOOL exists;

			if (m_face != nullptr)
				ThrowIfFailed(m_face->GetInformationalStrings(
					static_cast<DWRITE_INFORMATIONAL_STRING_ID>(fontInformation), &localizedStrings, &exists));
			else
				ThrowIfFailed(m_font->GetInformationalStrings(
					static_cast<DWRITE_INFORMATIONAL_STRING_ID>(fontInformation), &localizedStrings, &exists));

			if (exists)
			{
				const uint32_t stringCount = localizedStrings->GetCount();

				for (uint32_t i = 0; i < stringCount; ++i)
				{
					UINT32 length;
					localizedStrings->GetStringLength(i, &length);
					length++;
					std::vector<wchar_t> nameBuf(length + 1);
					localizedStrings->GetString(i, nameBuf.data(), length);

					std::vector<wchar_t> localeBuf;
					localizedStrings->GetLocaleNameLength(i, &length);
					if (length == 0) {
						localeBuf = nameBuf;
					} else {
						length++;
						localeBuf.resize(length + 1);
						localizedStrings->GetLocaleName(i, localeBuf.data(), length);
					}

					ThrowIfFailed(map->Insert(ref new String(localeBuf.data()), ref new String(nameBuf.data())));
				}
			}

			return map->GetView();
		}

		Array<DWriteUnicodeRange>^ GetUnicodeRanges()
		{
			try
			{
				uint32 rangeCount = 0;
				uint32 actualRangeCount = 0;
				if (m_face != nullptr)
					m_face->GetUnicodeRanges(0, nullptr, &rangeCount);
				else if (m_font != nullptr)
					m_font->GetUnicodeRanges(0, nullptr, &rangeCount);

				if (rangeCount > 0)
				{
					std::vector<DWRITE_UNICODE_RANGE> ranges(rangeCount);
					if (m_face != nullptr)
						m_face->GetUnicodeRanges(rangeCount, ranges.data(), &actualRangeCount);
					else if (m_font != nullptr)
						m_font->GetUnicodeRanges(rangeCount, ranges.data(), &actualRangeCount);

					if (actualRangeCount > 0)
					{
						auto result = ref new Platform::Array<DWriteUnicodeRange>(actualRangeCount);
						for (uint32_t i = 0; i < actualRangeCount; ++i)
						{
							result[i].First = ranges[i].first;
							result[i].Last = ranges[i].last;
						}
						return result;
					}
				}

				auto fallback = GetFallbackUnicodeRanges();
				if (fallback != nullptr && fallback->Length > 0)
					return fallback;
			}
			catch (...)
			{
			}

			static DWriteUnicodeRange s_emptyDummy{};
			return Platform::ArrayReference<DWriteUnicodeRange>(&s_emptyDummy, 0);
		}

		Array<INT32>^ GetGlyphIndices(const Array<UINT32>^ indicies)
		{
			std::vector<unsigned short> glyphIndices(indicies->Length);
			auto output = ref new Platform::Array<INT32>(indicies->Length);
			ThrowIfFailed(GetFontFace()->GetGlyphIndices(indicies->Data, indicies->Length, glyphIndices.data()));

			for (uint32_t i = 0; i < indicies->Length; ++i)
				output[i] = static_cast<INT32>(glyphIndices[i]);
			return output;
		}

		INT32 GetGlyphIndice(UINT32 indicie)
		{
			UINT16 out = 0;
			ThrowIfFailed(GetFontFace()->GetGlyphIndices(&indicie, 1, &out));
			return static_cast<INT32>(out);
		}

		property UINT16 DesignUnitsPerEm
		{
			UINT16 get() { return GetMetrics().designUnitsPerEm; }
		}

		int64 GetGlyphMetricsPacked(UINT16 glyphIndex)
		{
			UINT16 indices[] = { glyphIndex };
			DWRITE_GLYPH_METRICS metrics;
			auto face = GetFontFace();
			ThrowIfFailed(face->GetDesignGlyphMetrics(indices, 1, &metrics, FALSE));

			uint64 aw = (uint32)metrics.advanceWidth;
			uint64 lsb = (uint32)metrics.leftSideBearing;
			return (int64)((lsb << 32) | aw);
		}

		Windows::Foundation::Rect GetDesignGlyphBounds(UINT16 glyphIndex)
		{
			auto face = GetFontFace();
			if (face == nullptr)
				return Windows::Foundation::Rect(0, 0, 0, 0);

			DWRITE_FONT_METRICS fm{};
			face->GetMetrics(&fm);
			if (fm.designUnitsPerEm > 0)
			{
				struct DesignOutlineSink : public IDWriteGeometrySink
				{
					float minX = 1e9f;
					float minY = 1e9f;
					float maxX = -1e9f;
					float maxY = -1e9f;
					bool hasPoints = false;

					ULONG STDMETHODCALLTYPE AddRef() override { return 1; }
					ULONG STDMETHODCALLTYPE Release() override { return 1; }
					HRESULT STDMETHODCALLTYPE QueryInterface(REFIID riid, void** ppv) override
					{
						if (riid == __uuidof(IDWriteGeometrySink) || riid == __uuidof(ID2D1SimplifiedGeometrySink) || riid == __uuidof(IUnknown))
						{
							*ppv = this;
							return S_OK;
						}
						*ppv = nullptr;
						return E_NOINTERFACE;
					}

					void Update(float x, float y)
					{
						if (x < minX) minX = x;
						if (x > maxX) maxX = x;
						if (y < minY) minY = y;
						if (y > maxY) maxY = y;
						hasPoints = true;
					}

					void STDMETHODCALLTYPE SetFillMode(D2D1_FILL_MODE) override {}
					void STDMETHODCALLTYPE SetSegmentFlags(D2D1_PATH_SEGMENT) override {}
					void STDMETHODCALLTYPE BeginFigure(D2D1_POINT_2F startPoint, D2D1_FIGURE_BEGIN) override { Update(startPoint.x, startPoint.y); }
					void STDMETHODCALLTYPE AddLines(const D2D1_POINT_2F* points, UINT32 pointsCount) override
					{
						for (UINT32 i = 0; i < pointsCount; ++i) Update(points[i].x, points[i].y);
					}
					void STDMETHODCALLTYPE AddBeziers(const D2D1_BEZIER_SEGMENT* beziers, UINT32 beziersCount) override
					{
						for (UINT32 i = 0; i < beziersCount; ++i)
						{
							Update(beziers[i].point1.x, beziers[i].point1.y);
							Update(beziers[i].point2.x, beziers[i].point2.y);
							Update(beziers[i].point3.x, beziers[i].point3.y);
						}
					}
					void STDMETHODCALLTYPE EndFigure(D2D1_FIGURE_END) override {}
					HRESULT STDMETHODCALLTYPE Close() override { return S_OK; }
				};

				DesignOutlineSink sink;
				FLOAT adv = 0.0f;
				if (SUCCEEDED(face->GetGlyphRunOutline(
					static_cast<FLOAT>(fm.designUnitsPerEm),
					&glyphIndex,
					&adv,
					nullptr,
					1,
					FALSE,
					FALSE,
					&sink)) && sink.hasPoints)
				{
					float w = sink.maxX - sink.minX;
					float h = sink.maxY - sink.minY;
					if (w > 0)
						return Windows::Foundation::Rect(sink.minX, sink.minY, w, h > 0 ? h : 1.0f);
				}
			}

			UINT16 indices[] = { glyphIndex };
			DWRITE_GLYPH_METRICS metrics{};
			if (SUCCEEDED(face->GetDesignGlyphMetrics(indices, 1, &metrics, FALSE)))
			{
				float left = (float)metrics.leftSideBearing;
				float width = (float)((double)metrics.advanceWidth - metrics.leftSideBearing - metrics.rightSideBearing);
				float top = (float)metrics.topSideBearing;
				float height = (float)((double)metrics.advanceHeight - metrics.topSideBearing - metrics.bottomSideBearing);
				if (width > 0)
					return Windows::Foundation::Rect(left, top, width, height > 0 ? height : 1.0f);
			}
			return Windows::Foundation::Rect(0, 0, 0, 0);
		}

		IVectorView<Platform::String^>^ GetTableTags()
		{
			auto tags = ref new Vector<Platform::String^>();
			auto face = GetFontFace();
			const void* tableData = nullptr;
			UINT32 tableSize = 0;
			void* context = nullptr;
			BOOL exists = false;

			// Passing tag = 0 retrieves the OpenType Table Directory header
			if (SUCCEEDED(face->TryGetFontTable(0, &tableData, &tableSize, &context, &exists)) && exists)
			{
				const uint8_t* bytes = static_cast<const uint8_t*>(tableData);
				if (tableSize >= 12)
				{
					// numTables is a 16-bit Big-Endian uint at offset 4
					uint16_t numTables = (bytes[4] << 8) | bytes[5];
					for (uint16_t i = 0; i < numTables; ++i)
					{
						size_t offset = 12 + (i * 16);
						if (offset + 4 <= tableSize)
						{
							wchar_t tagChars[5] = {
								static_cast<wchar_t>(bytes[offset]),
								static_cast<wchar_t>(bytes[offset + 1]),
								static_cast<wchar_t>(bytes[offset + 2]),
								static_cast<wchar_t>(bytes[offset + 3]),
								L'\0'
							};
							tags->Append(ref new Platform::String(tagChars));
						}
					}
				}
				face->ReleaseFontTable(context);
			}
			return tags->GetView();
		}

		Array<uint8>^ GetFontTable(String^ tagStr)
		{
			if (tagStr == nullptr || tagStr->Length() != 4)
				throw ref new InvalidArgumentException("Tag must be 4 characters.");

			UINT32 tag = DWRITE_MAKE_OPENTYPE_TAG(
				(char)tagStr->Data()[0], (char)tagStr->Data()[1], (char)tagStr->Data()[2], (char)tagStr->Data()[3]);

			const void* tableData;
			UINT32 tableSize;
			BOOL exists;
			void* context;
			auto face = GetFontFace();
			ThrowIfFailed(face->TryGetFontTable(tag, &tableData, &tableSize, &context, &exists));

			if (!exists)
				return nullptr;

			auto arr = ref new Array<uint8>(tableSize);
			if (tableSize > 0)
				memcpy(arr->Data, tableData, tableSize);

			face->ReleaseFontTable(context);
			return arr;
		}

		DWriteFontTableSession^ OpenTable(String^ tagStr)
		{
			if (tagStr == nullptr || tagStr->Length() != 4)
				throw ref new InvalidArgumentException("Tag must be 4 characters.");

			UINT32 tag = DWRITE_MAKE_OPENTYPE_TAG(
				(char)tagStr->Data()[0], (char)tagStr->Data()[1], (char)tagStr->Data()[2], (char)tagStr->Data()[3]);

			return ref new DWriteFontTableSession(GetFontFace(), tag);
		}


		DWriteFontFace^ CreateVariant(Windows::UI::Xaml::Media::StyleSimulations simulation, IVectorView<DWriteFontAxis^>^ axis)
		{
			if ((axis == nullptr || axis->Size == 0) && simulation == Windows::UI::Xaml::Media::StyleSimulations::None)
				return this;

			auto baseFace = GetFontFace();
			if (baseFace == nullptr)
				return nullptr;

			std::vector<DWRITE_FONT_AXIS_VALUE> values;
			if (axis != nullptr && axis->Size > 0)
			{
				values.reserve(axis->Size);
				for (unsigned int i = 0; i < axis->Size; ++i)
					values.push_back(axis->GetAt(i)->GetDWriteValue());
			}

			ComPtr<IDWriteFontFace3> f3;
			ComPtr<IDWriteFontFaceReference1> faceRef1;

			ComPtr<IDWriteFontFace5> face5;
			baseFace.As(&face5);

			ComPtr<IDWriteFontResource> resource;
			if (face5 != nullptr)
			{
				face5->GetFontResource(&resource);
			}

			if (resource != nullptr)
			{
				ComPtr<IDWriteFontFace5> face5_var;
				if (SUCCEEDED(resource->CreateFontFace(
					ToDWriteFontSimulations(simulation),
					values.data(),
					static_cast<UINT32>(values.size()),
					&face5_var)) && face5_var != nullptr)
				{
					face5_var.As(&f3);
				}

				resource->CreateFontFaceReference(
					ToDWriteFontSimulations(simulation),
					values.data(),
					static_cast<UINT32>(values.size()),
					&faceRef1);
			}

			if (f3 == nullptr)
			{
				ComPtr<IDWriteFontFaceReference> faceRef = GetReference();
				if (faceRef != nullptr)
				{
					faceRef->CreateFontFaceWithSimulations(ToDWriteFontSimulations(simulation), &f3);
				}
				else if (baseFace != nullptr)
				{
					f3 = baseFace;
				}
			}

			if (f3 == nullptr)
				return nullptr;

			DWriteFontFace^ variant = ref new DWriteFontFace(f3);
			variant->m_isVariant = true;
			variant->m_font = m_font;
			if (m_dwProperties != nullptr)
				variant->m_dwProperties = m_dwProperties->CloneWithSimulations(simulation);
			variant->m_axisValues = values;

			if (faceRef1 != nullptr)
			{
				variant->m_fontResource = faceRef1;
			}
			else
			{
				ComPtr<IDWriteFontFaceReference> ref;
				if (SUCCEEDED(f3->GetFontFaceReference(&ref)))
					variant->m_fontResource = ref;
				else if (m_fontResource != nullptr)
					variant->m_fontResource = m_fontResource;
			}

			return variant;
		}


		FontEmbeddingType GetEmbeddingType()
		{
			if (!m_loadedEmbed)
			{
				const void* tableData;
				UINT32 tableSize;
				BOOL exists;
				void* context;
				auto face = GetFontFace();
				ThrowIfFailed(face->TryGetFontTable(DWRITE_MAKE_OPENTYPE_TAG('O', 'S', '/', '2'), &tableData, &tableSize, &context, &exists));

				if (exists)
				{
					auto reader = ref new OS2TableReader(tableData, tableSize);
					m_embeddingType = reader->EmbeddingType;
					delete reader;
				}
				else
					m_embeddingType = FontEmbeddingType::Installable;

				face->ReleaseFontTable(&tableData);
				m_loadedEmbed = true;
			}

			return m_embeddingType;
		}


	internal:
		DWriteFontFace(ComPtr <IDWriteFontFace3> face)
		{
			m_face = face;
		}

		DWriteFontFace(ComPtr<IDWriteFont3> font, DWriteProperties^ properties)
		{
			m_font = font;
			m_dwProperties = properties;
		};

		const std::vector<DWRITE_FONT_AXIS_VALUE>& GetAxisValues()
		{
			return m_axisValues;
		}

		ComPtr<IDWriteFontCollection3> GetFontCollection()
		{
			ComPtr<IDWriteFontCollection3> fontCollection;
			if (m_font != nullptr)
			{
				ComPtr<IDWriteFontFamily> family;
				if (SUCCEEDED(m_font->GetFontFamily(&family)) && family != nullptr)
				{
					ComPtr<IDWriteFontCollection> col;
					if (SUCCEEDED(family->GetFontCollection(&col)) && col != nullptr)
					{
						col.As<IDWriteFontCollection3>(&fontCollection);
						if (fontCollection != nullptr)
							return fontCollection;
					}
				}
			}

			// Fallback: try getting font collection via font face reference
			ComPtr<IDWriteFontFaceReference> ref = GetReference();
			if (ref != nullptr)
			{
				ComPtr<IDWriteFontSet> fontSet;
				ComPtr<IDWriteFontSet3> fontSet3;
				// Try creating font set from reference if supported, or via factory
			}

			return nullptr;
		}


		ComPtr<IDWriteFontFaceReference> GetReference()
		{
			std::lock_guard<std::mutex> lock(m_faceMutex);
			return GetReferenceLocked();
		}

		ComPtr<IDWriteFontFace3> TryGetExistingFontFace()
		{
			std::lock_guard<std::mutex> lock(m_faceMutex);
			return m_face;
		}

		ComPtr<IDWriteFontFace3> GetTemporaryFontFace()
		{
			std::lock_guard<std::mutex> lock(m_faceMutex);
			if (m_face != nullptr)
				return m_face;

			return CreateFontFaceCoreLocked();
		}

		ComPtr<IDWriteFontFace3> GetFontFace()
		{
			std::lock_guard<std::mutex> lock(m_faceMutex);
			if (m_face != nullptr)
				return m_face;

			m_face = CreateFontFaceCoreLocked();
			return m_face;
		}

		ComPtr<IDWriteFontFace3> CreateFontFaceCore()
		{
			std::lock_guard<std::mutex> lock(m_faceMutex);
			return CreateFontFaceCoreLocked();
		}

		DWRITE_FONT_METRICS1 GetMetrics()
		{
			DWRITE_FONT_METRICS1 metrics{};
			if (m_face != nullptr)
				m_face->GetMetrics(&metrics);
			else if (m_font != nullptr)
				m_font->GetMetrics(&metrics);

			return metrics;
		}

		void SetProperties(DWriteProperties^ props)
		{
			m_dwProperties = props;
		}

		ComPtr<IDWriteFontFace3> m_face = nullptr;
		ComPtr<IDWriteFont3> m_font = nullptr;

		DWriteProperties^ m_dwProperties = nullptr;
		std::vector<DWRITE_FONT_AXIS_VALUE> m_axisValues;

	private:
		inline DWriteFontFace() { }

		Array<DWriteUnicodeRange>^ GetFallbackUnicodeRanges()
		{
			try
			{
				// Fallback: If DirectWrite GetUnicodeRanges returns 0 ranges (e.g. legacy/custom fonts lacking OS/2 range bits),
				// scan code points using GetGlyphIndices to find mapped glyphs and construct ranges.
				auto fontFace = GetFontFace();
				if (fontFace != nullptr)
				{
					std::vector<DWriteUnicodeRange> fallbackRanges;
					const UINT32 maxCodePoint = 0x10FFFF;
					const UINT32 chunkSize = 0x10000;

					std::vector<UINT32> codePoints(chunkSize);
					std::vector<UINT16> glyphIndices(chunkSize);

					UINT32 rangeStart = 0;
					bool inRange = false;
					UINT32 lastValidCodePoint = 0;

					for (UINT32 base = 0; base <= maxCodePoint; base += chunkSize)
					{
						UINT32 count = (std::min)(chunkSize, maxCodePoint + 1 - base);
						for (UINT32 i = 0; i < count; ++i)
							codePoints[i] = base + i;

						HRESULT hr = fontFace->GetGlyphIndices(codePoints.data(), count, glyphIndices.data());
						if (FAILED(hr))
							continue;

						for (UINT32 i = 0; i < count; ++i)
						{
							if (glyphIndices[i] != 0)
							{
								UINT32 cp = base + i;
								if (!inRange)
								{
									inRange = true;
									rangeStart = cp;
								}
								lastValidCodePoint = cp;
							}
							else if (inRange)
							{
								inRange = false;
								DWriteUnicodeRange r;
								r.First = rangeStart;
								r.Last = lastValidCodePoint;
								fallbackRanges.push_back(r);
							}
						}
					}

					if (inRange)
					{
						DWriteUnicodeRange r;
						r.First = rangeStart;
						r.Last = lastValidCodePoint;
						fallbackRanges.push_back(r);
					}

					if (!fallbackRanges.empty())
					{
						auto result = ref new Platform::Array<DWriteUnicodeRange>(static_cast<uint32>(fallbackRanges.size()));
						for (size_t i = 0; i < fallbackRanges.size(); ++i)
							result[static_cast<uint32>(i)] = fallbackRanges[i];
						return result;
					}
				}
			}
			catch (...)
			{
			}

			static DWriteUnicodeRange s_emptyDummy{};
			return Platform::ArrayReference<DWriteUnicodeRange>(&s_emptyDummy, 0);
		}

		ComPtr<IDWriteFontFaceReference> GetReferenceLocked()
		{
			if (m_fontResource == nullptr)
			{
				ComPtr<IDWriteFontFaceReference> ref;

				if (m_face != nullptr)
					ThrowIfFailed(m_face->GetFontFaceReference(&ref));
				else
					ThrowIfFailed(m_font->GetFontFaceReference(&ref));

				m_fontResource = ref;
			}

			return m_fontResource;
		}

		ComPtr<IDWriteFontFace3> CreateFontFaceCoreLocked()
		{
			if (m_isVariant)
			{
				if (m_fontResource != nullptr)
				{
					ComPtr<IDWriteFontFaceReference1> faceRef1;
					if (SUCCEEDED(m_fontResource.As(&faceRef1)))
					{
						ComPtr<IDWriteFontFace5> face5;
						if (SUCCEEDED(faceRef1->CreateFontFace(&face5)) && face5 != nullptr)
						{
							ComPtr<IDWriteFontFace3> f3;
							if (SUCCEEDED(face5.As(&f3)))
								return f3;
						}
					}
				}

				if (m_font != nullptr && !m_axisValues.empty())
				{
					DWRITE_FONT_SIMULATIONS sim = m_dwProperties != nullptr
						? ToDWriteFontSimulations(m_dwProperties->Simulations)
						: DWRITE_FONT_SIMULATIONS_NONE;

					ComPtr<IDWriteFontFaceReference> baseRef;
					if (SUCCEEDED(m_font->GetFontFaceReference(&baseRef)) && baseRef != nullptr)
					{
						ComPtr<IDWriteFontFace3> baseFace;
						if (SUCCEEDED(baseRef->CreateFontFace(&baseFace)) && baseFace != nullptr)
						{
							ComPtr<IDWriteFontFace5> baseFace5;
							ComPtr<IDWriteFontResource> resource;
							if (SUCCEEDED(baseFace.As(&baseFace5)) && baseFace5 != nullptr &&
								SUCCEEDED(baseFace5->GetFontResource(&resource)) && resource != nullptr)
							{
								ComPtr<IDWriteFontFace5> varFace5;
								if (SUCCEEDED(resource->CreateFontFace(
									sim,
									m_axisValues.data(),
									static_cast<UINT32>(m_axisValues.size()),
									&varFace5)) && varFace5 != nullptr)
								{
									ComPtr<IDWriteFontFaceReference1> varRef1;
									if (SUCCEEDED(resource->CreateFontFaceReference(
										sim,
										m_axisValues.data(),
										static_cast<UINT32>(m_axisValues.size()),
										&varRef1)) && varRef1 != nullptr)
									{
										m_fontResource = varRef1;
									}

									ComPtr<IDWriteFontFace3> f3;
									if (SUCCEEDED(varFace5.As(&f3)))
										return f3;
								}
							}
						}
					}
				}
			}

			ComPtr<IDWriteFontFaceReference> faceRef = GetReferenceLocked();
			if (faceRef != nullptr)
			{
				ComPtr<IDWriteFontFace3> face;
				if (m_dwProperties != nullptr && m_dwProperties->Simulations != Windows::UI::Xaml::Media::StyleSimulations::None)
				{
					if (SUCCEEDED(faceRef->CreateFontFaceWithSimulations(ToDWriteFontSimulations(m_dwProperties->Simulations), &face)))
						return face;
				}

				if (SUCCEEDED(faceRef->CreateFontFace(&face)))
					return face;
			}

			return nullptr;
		}

		bool m_isVariant = false;
		bool m_loadedEmbed = false;

		FontEmbeddingType m_embeddingType = FontEmbeddingType::Installable;
		ComPtr<IDWriteFontFaceReference> m_fontResource = nullptr;
		std::mutex m_faceMutex;
	};
}
