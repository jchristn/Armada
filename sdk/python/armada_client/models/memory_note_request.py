from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.memory_scope_enum import MemoryScopeEnum
from ..models.memory_type_enum import MemoryTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="MemoryNoteRequest")

_WIRE_NAMES = camel_names(
    "MemoryScope",
    "Type",
    "Topic",
    "Key",
    "Summary",
    "Content",
    "Salience",
    "Tags",
    "Pinned",
    "FromUntrusted",
    "VesselId",
    "SourceDetail",
    "ExpectedVersion",
)


@_attrs_define
class MemoryNoteRequest:
    """
    Attributes:
        memory_scope (MemoryScopeEnum | None | Unset):
        type_ (MemoryTypeEnum | None | Unset):
        topic (None | str | Unset):
        key (None | str | Unset):
        summary (None | str | Unset):
        content (None | str | Unset):
        salience (float | None | Unset):
        tags (list[str] | None | Unset):
        pinned (bool | None | Unset):
        from_untrusted (bool | None | Unset):
        vessel_id (None | str | Unset):
        source_detail (None | str | Unset):
        expected_version (int | None | Unset):
    """

    memory_scope: MemoryScopeEnum | None | Unset = UNSET
    type_: MemoryTypeEnum | None | Unset = UNSET
    topic: None | str | Unset = UNSET
    key: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    content: None | str | Unset = UNSET
    salience: float | None | Unset = UNSET
    tags: list[str] | None | Unset = UNSET
    pinned: bool | None | Unset = UNSET
    from_untrusted: bool | None | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    source_detail: None | str | Unset = UNSET
    expected_version: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        memory_scope: None | str | Unset
        if isinstance(self.memory_scope, Unset):
            memory_scope = UNSET
        elif isinstance(self.memory_scope, MemoryScopeEnum):
            memory_scope = self.memory_scope.value
        else:
            memory_scope = self.memory_scope

        type_: None | str | Unset
        if isinstance(self.type_, Unset):
            type_ = UNSET
        elif isinstance(self.type_, MemoryTypeEnum):
            type_ = self.type_.value
        else:
            type_ = self.type_

        topic: None | str | Unset
        if isinstance(self.topic, Unset):
            topic = UNSET
        else:
            topic = self.topic

        key: None | str | Unset
        if isinstance(self.key, Unset):
            key = UNSET
        else:
            key = self.key

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        content: None | str | Unset
        if isinstance(self.content, Unset):
            content = UNSET
        else:
            content = self.content

        salience: float | None | Unset
        if isinstance(self.salience, Unset):
            salience = UNSET
        else:
            salience = self.salience

        tags: list[str] | None | Unset
        if isinstance(self.tags, Unset):
            tags = UNSET
        elif isinstance(self.tags, list):
            tags = self.tags

        else:
            tags = self.tags

        pinned: bool | None | Unset
        if isinstance(self.pinned, Unset):
            pinned = UNSET
        else:
            pinned = self.pinned

        from_untrusted: bool | None | Unset
        if isinstance(self.from_untrusted, Unset):
            from_untrusted = UNSET
        else:
            from_untrusted = self.from_untrusted

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        source_detail: None | str | Unset
        if isinstance(self.source_detail, Unset):
            source_detail = UNSET
        else:
            source_detail = self.source_detail

        expected_version: int | None | Unset
        if isinstance(self.expected_version, Unset):
            expected_version = UNSET
        else:
            expected_version = self.expected_version

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if memory_scope is not UNSET:
            field_dict["MemoryScope"] = memory_scope
        if type_ is not UNSET:
            field_dict["Type"] = type_
        if topic is not UNSET:
            field_dict["Topic"] = topic
        if key is not UNSET:
            field_dict["Key"] = key
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if content is not UNSET:
            field_dict["Content"] = content
        if salience is not UNSET:
            field_dict["Salience"] = salience
        if tags is not UNSET:
            field_dict["Tags"] = tags
        if pinned is not UNSET:
            field_dict["Pinned"] = pinned
        if from_untrusted is not UNSET:
            field_dict["FromUntrusted"] = from_untrusted
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if source_detail is not UNSET:
            field_dict["SourceDetail"] = source_detail
        if expected_version is not UNSET:
            field_dict["ExpectedVersion"] = expected_version

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_memory_scope(data: object) -> MemoryScopeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                memory_scope_type_0 = MemoryScopeEnum(data)

                return memory_scope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MemoryScopeEnum | None | Unset, data)

        memory_scope = _parse_memory_scope(d.pop("MemoryScope", UNSET))

        def _parse_type_(data: object) -> MemoryTypeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                type_type_0 = MemoryTypeEnum(data)

                return type_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MemoryTypeEnum | None | Unset, data)

        type_ = _parse_type_(d.pop("Type", UNSET))

        def _parse_topic(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        topic = _parse_topic(d.pop("Topic", UNSET))

        def _parse_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key = _parse_key(d.pop("Key", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_content(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        content = _parse_content(d.pop("Content", UNSET))

        def _parse_salience(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        salience = _parse_salience(d.pop("Salience", UNSET))

        def _parse_tags(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                tags_type_0 = cast(list[str], data)

                return tags_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        tags = _parse_tags(d.pop("Tags", UNSET))

        def _parse_pinned(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        pinned = _parse_pinned(d.pop("Pinned", UNSET))

        def _parse_from_untrusted(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        from_untrusted = _parse_from_untrusted(d.pop("FromUntrusted", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_source_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_detail = _parse_source_detail(d.pop("SourceDetail", UNSET))

        def _parse_expected_version(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        expected_version = _parse_expected_version(d.pop("ExpectedVersion", UNSET))

        memory_note_request = cls(
            memory_scope=memory_scope,
            type_=type_,
            topic=topic,
            key=key,
            summary=summary,
            content=content,
            salience=salience,
            tags=tags,
            pinned=pinned,
            from_untrusted=from_untrusted,
            vessel_id=vessel_id,
            source_detail=source_detail,
            expected_version=expected_version,
        )

        memory_note_request.additional_properties = d
        return memory_note_request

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
