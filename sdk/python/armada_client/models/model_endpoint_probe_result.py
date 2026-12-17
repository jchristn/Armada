from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ModelEndpointProbeResult")

_WIRE_NAMES = camel_names(
    "Success",
    "LatencyMs",
    "TimestampUtc",
    "BaseUrl",
    "StatusCode",
    "Error",
    "EmbeddingDimensions",
    "SampleText",
    "Note",
    "DiscoveredContextLength",
    "DiscoveredContextSource",
    "ContextDiscoveryNote",
)


@_attrs_define
class ModelEndpointProbeResult:
    """
    Attributes:
        success (bool):
        latency_ms (int):
        timestamp_utc (datetime.datetime):
        base_url (None | str | Unset):
        status_code (int | None | Unset):
        error (None | str | Unset):
        embedding_dimensions (int | None | Unset):
        sample_text (None | str | Unset):
        note (None | str | Unset):
        discovered_context_length (int | None | Unset):
        discovered_context_source (None | str | Unset):
        context_discovery_note (None | str | Unset):
    """

    success: bool
    latency_ms: int
    timestamp_utc: datetime.datetime
    base_url: None | str | Unset = UNSET
    status_code: int | None | Unset = UNSET
    error: None | str | Unset = UNSET
    embedding_dimensions: int | None | Unset = UNSET
    sample_text: None | str | Unset = UNSET
    note: None | str | Unset = UNSET
    discovered_context_length: int | None | Unset = UNSET
    discovered_context_source: None | str | Unset = UNSET
    context_discovery_note: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        success = self.success

        latency_ms = self.latency_ms

        timestamp_utc = utc_text(self.timestamp_utc)

        base_url: None | str | Unset
        if isinstance(self.base_url, Unset):
            base_url = UNSET
        else:
            base_url = self.base_url

        status_code: int | None | Unset
        if isinstance(self.status_code, Unset):
            status_code = UNSET
        else:
            status_code = self.status_code

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

        embedding_dimensions: int | None | Unset
        if isinstance(self.embedding_dimensions, Unset):
            embedding_dimensions = UNSET
        else:
            embedding_dimensions = self.embedding_dimensions

        sample_text: None | str | Unset
        if isinstance(self.sample_text, Unset):
            sample_text = UNSET
        else:
            sample_text = self.sample_text

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        discovered_context_length: int | None | Unset
        if isinstance(self.discovered_context_length, Unset):
            discovered_context_length = UNSET
        else:
            discovered_context_length = self.discovered_context_length

        discovered_context_source: None | str | Unset
        if isinstance(self.discovered_context_source, Unset):
            discovered_context_source = UNSET
        else:
            discovered_context_source = self.discovered_context_source

        context_discovery_note: None | str | Unset
        if isinstance(self.context_discovery_note, Unset):
            context_discovery_note = UNSET
        else:
            context_discovery_note = self.context_discovery_note

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Success": success,
                "LatencyMs": latency_ms,
                "TimestampUtc": timestamp_utc,
            }
        )
        if base_url is not UNSET:
            field_dict["BaseUrl"] = base_url
        if status_code is not UNSET:
            field_dict["StatusCode"] = status_code
        if error is not UNSET:
            field_dict["Error"] = error
        if embedding_dimensions is not UNSET:
            field_dict["EmbeddingDimensions"] = embedding_dimensions
        if sample_text is not UNSET:
            field_dict["SampleText"] = sample_text
        if note is not UNSET:
            field_dict["Note"] = note
        if discovered_context_length is not UNSET:
            field_dict["DiscoveredContextLength"] = discovered_context_length
        if discovered_context_source is not UNSET:
            field_dict["DiscoveredContextSource"] = discovered_context_source
        if context_discovery_note is not UNSET:
            field_dict["ContextDiscoveryNote"] = context_discovery_note

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        success = d.pop("Success")

        latency_ms = d.pop("LatencyMs")

        timestamp_utc = datetime.datetime.fromisoformat(d.pop("TimestampUtc"))

        def _parse_base_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        base_url = _parse_base_url(d.pop("BaseUrl", UNSET))

        def _parse_status_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        status_code = _parse_status_code(d.pop("StatusCode", UNSET))

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        def _parse_embedding_dimensions(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        embedding_dimensions = _parse_embedding_dimensions(d.pop("EmbeddingDimensions", UNSET))

        def _parse_sample_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        sample_text = _parse_sample_text(d.pop("SampleText", UNSET))

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        def _parse_discovered_context_length(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        discovered_context_length = _parse_discovered_context_length(d.pop("DiscoveredContextLength", UNSET))

        def _parse_discovered_context_source(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        discovered_context_source = _parse_discovered_context_source(d.pop("DiscoveredContextSource", UNSET))

        def _parse_context_discovery_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        context_discovery_note = _parse_context_discovery_note(d.pop("ContextDiscoveryNote", UNSET))

        model_endpoint_probe_result = cls(
            success=success,
            latency_ms=latency_ms,
            timestamp_utc=timestamp_utc,
            base_url=base_url,
            status_code=status_code,
            error=error,
            embedding_dimensions=embedding_dimensions,
            sample_text=sample_text,
            note=note,
            discovered_context_length=discovered_context_length,
            discovered_context_source=discovered_context_source,
            context_discovery_note=context_discovery_note,
        )

        model_endpoint_probe_result.additional_properties = d
        return model_endpoint_probe_result

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
