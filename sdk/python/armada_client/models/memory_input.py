from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.memory_scope_enum import MemoryScopeEnum
from ..models.memory_source_kind_enum import MemorySourceKindEnum
from ..models.memory_type_enum import MemoryTypeEnum
from ..models.scope_enum import ScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MemoryInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "Scope",
    "Type",
    "Topic",
    "Key",
    "Summary",
    "Content",
    "Salience",
    "Version",
    "SourceKind",
    "SourceVoyageId",
    "SourceMissionId",
    "SourceVesselId",
    "SourceDetail",
    "VesselId",
    "Tags",
    "MemoryScope",
    "EmployeeId",
    "Pinned",
    "FromUntrusted",
    "WrittenByEmployeeId",
    "WrittenByUserId",
    "LineageId",
    "RequestedByUserId",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class MemoryInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        scope (ScopeEnum | Unset):
        type_ (MemoryTypeEnum | Unset):
        topic (None | str | Unset):
        key (None | str | Unset):
        summary (None | str | Unset):
        content (str | Unset):
        salience (float | Unset):
        version (int | Unset):
        source_kind (MemorySourceKindEnum | Unset):
        source_voyage_id (None | str | Unset):
        source_mission_id (None | str | Unset):
        source_vessel_id (None | str | Unset):
        source_detail (None | str | Unset):
        vessel_id (None | str | Unset):
        tags (list[str] | Unset):
        memory_scope (MemoryScopeEnum | Unset):
        employee_id (None | str | Unset):
        pinned (bool | Unset):
        from_untrusted (bool | Unset):
        written_by_employee_id (None | str | Unset):
        written_by_user_id (None | str | Unset):
        lineage_id (None | str | Unset):
        requested_by_user_id (None | str | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    scope: ScopeEnum | Unset = UNSET
    type_: MemoryTypeEnum | Unset = UNSET
    topic: None | str | Unset = UNSET
    key: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    content: str | Unset = UNSET
    salience: float | Unset = UNSET
    version: int | Unset = UNSET
    source_kind: MemorySourceKindEnum | Unset = UNSET
    source_voyage_id: None | str | Unset = UNSET
    source_mission_id: None | str | Unset = UNSET
    source_vessel_id: None | str | Unset = UNSET
    source_detail: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    tags: list[str] | Unset = UNSET
    memory_scope: MemoryScopeEnum | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    pinned: bool | Unset = UNSET
    from_untrusted: bool | Unset = UNSET
    written_by_employee_id: None | str | Unset = UNSET
    written_by_user_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    requested_by_user_id: None | str | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        scope: str | Unset = UNSET
        if not isinstance(self.scope, Unset):
            scope = self.scope.value

        type_: str | Unset = UNSET
        if not isinstance(self.type_, Unset):
            type_ = self.type_.value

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

        content = self.content

        salience = self.salience

        version = self.version

        source_kind: str | Unset = UNSET
        if not isinstance(self.source_kind, Unset):
            source_kind = self.source_kind.value

        source_voyage_id: None | str | Unset
        if isinstance(self.source_voyage_id, Unset):
            source_voyage_id = UNSET
        else:
            source_voyage_id = self.source_voyage_id

        source_mission_id: None | str | Unset
        if isinstance(self.source_mission_id, Unset):
            source_mission_id = UNSET
        else:
            source_mission_id = self.source_mission_id

        source_vessel_id: None | str | Unset
        if isinstance(self.source_vessel_id, Unset):
            source_vessel_id = UNSET
        else:
            source_vessel_id = self.source_vessel_id

        source_detail: None | str | Unset
        if isinstance(self.source_detail, Unset):
            source_detail = UNSET
        else:
            source_detail = self.source_detail

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        tags: list[str] | Unset = UNSET
        if not isinstance(self.tags, Unset):
            tags = self.tags

        memory_scope: str | Unset = UNSET
        if not isinstance(self.memory_scope, Unset):
            memory_scope = self.memory_scope.value

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        pinned = self.pinned

        from_untrusted = self.from_untrusted

        written_by_employee_id: None | str | Unset
        if isinstance(self.written_by_employee_id, Unset):
            written_by_employee_id = UNSET
        else:
            written_by_employee_id = self.written_by_employee_id

        written_by_user_id: None | str | Unset
        if isinstance(self.written_by_user_id, Unset):
            written_by_user_id = UNSET
        else:
            written_by_user_id = self.written_by_user_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        requested_by_user_id: None | str | Unset
        if isinstance(self.requested_by_user_id, Unset):
            requested_by_user_id = UNSET
        else:
            requested_by_user_id = self.requested_by_user_id

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if scope is not UNSET:
            field_dict["Scope"] = scope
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
        if version is not UNSET:
            field_dict["Version"] = version
        if source_kind is not UNSET:
            field_dict["SourceKind"] = source_kind
        if source_voyage_id is not UNSET:
            field_dict["SourceVoyageId"] = source_voyage_id
        if source_mission_id is not UNSET:
            field_dict["SourceMissionId"] = source_mission_id
        if source_vessel_id is not UNSET:
            field_dict["SourceVesselId"] = source_vessel_id
        if source_detail is not UNSET:
            field_dict["SourceDetail"] = source_detail
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if tags is not UNSET:
            field_dict["Tags"] = tags
        if memory_scope is not UNSET:
            field_dict["MemoryScope"] = memory_scope
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if pinned is not UNSET:
            field_dict["Pinned"] = pinned
        if from_untrusted is not UNSET:
            field_dict["FromUntrusted"] = from_untrusted
        if written_by_employee_id is not UNSET:
            field_dict["WrittenByEmployeeId"] = written_by_employee_id
        if written_by_user_id is not UNSET:
            field_dict["WrittenByUserId"] = written_by_user_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if requested_by_user_id is not UNSET:
            field_dict["RequestedByUserId"] = requested_by_user_id
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        _scope = d.pop("Scope", UNSET)
        scope: ScopeEnum | Unset
        if isinstance(_scope, Unset):
            scope = UNSET
        else:
            scope = ScopeEnum(_scope)

        _type_ = d.pop("Type", UNSET)
        type_: MemoryTypeEnum | Unset
        if isinstance(_type_, Unset):
            type_ = UNSET
        else:
            type_ = MemoryTypeEnum(_type_)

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

        content = d.pop("Content", UNSET)

        salience = d.pop("Salience", UNSET)

        version = d.pop("Version", UNSET)

        _source_kind = d.pop("SourceKind", UNSET)
        source_kind: MemorySourceKindEnum | Unset
        if isinstance(_source_kind, Unset):
            source_kind = UNSET
        else:
            source_kind = MemorySourceKindEnum(_source_kind)

        def _parse_source_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_voyage_id = _parse_source_voyage_id(d.pop("SourceVoyageId", UNSET))

        def _parse_source_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_mission_id = _parse_source_mission_id(d.pop("SourceMissionId", UNSET))

        def _parse_source_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_vessel_id = _parse_source_vessel_id(d.pop("SourceVesselId", UNSET))

        def _parse_source_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_detail = _parse_source_detail(d.pop("SourceDetail", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        tags = cast(list[str], d.pop("Tags", UNSET))

        _memory_scope = d.pop("MemoryScope", UNSET)
        memory_scope: MemoryScopeEnum | Unset
        if isinstance(_memory_scope, Unset):
            memory_scope = UNSET
        else:
            memory_scope = MemoryScopeEnum(_memory_scope)

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        pinned = d.pop("Pinned", UNSET)

        from_untrusted = d.pop("FromUntrusted", UNSET)

        def _parse_written_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        written_by_employee_id = _parse_written_by_employee_id(d.pop("WrittenByEmployeeId", UNSET))

        def _parse_written_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        written_by_user_id = _parse_written_by_user_id(d.pop("WrittenByUserId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_requested_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        requested_by_user_id = _parse_requested_by_user_id(d.pop("RequestedByUserId", UNSET))

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        memory_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            scope=scope,
            type_=type_,
            topic=topic,
            key=key,
            summary=summary,
            content=content,
            salience=salience,
            version=version,
            source_kind=source_kind,
            source_voyage_id=source_voyage_id,
            source_mission_id=source_mission_id,
            source_vessel_id=source_vessel_id,
            source_detail=source_detail,
            vessel_id=vessel_id,
            tags=tags,
            memory_scope=memory_scope,
            employee_id=employee_id,
            pinned=pinned,
            from_untrusted=from_untrusted,
            written_by_employee_id=written_by_employee_id,
            written_by_user_id=written_by_user_id,
            lineage_id=lineage_id,
            requested_by_user_id=requested_by_user_id,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        memory_input.additional_properties = d
        return memory_input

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
