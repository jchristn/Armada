from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.tracked_entity_type_enum import TrackedEntityTypeEnum
from ..models.tracked_work_state_enum import TrackedWorkStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.tracked_work_snapshot import TrackedWorkSnapshot


T = TypeVar("T", bound="TrackedWork")

_WIRE_NAMES = camel_names(
    "Id",
    "ConversationId",
    "EntityType",
    "EntityId",
    "Title",
    "State",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "Status",
    "SnapshotHash",
    "LastChangeUtc",
    "CompletedUtc",
    "Snapshot",
    "EmployeeId",
    "LineageId",
)


@_attrs_define
class TrackedWork:
    """
    Attributes:
        id (str):
        conversation_id (str):
        entity_type (TrackedEntityTypeEnum):
        entity_id (str):
        title (str):
        state (TrackedWorkStateEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        status (None | str | Unset):
        snapshot_hash (None | str | Unset):
        last_change_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
        snapshot (None | TrackedWorkSnapshot | Unset):
        employee_id (None | str | Unset):
        lineage_id (None | str | Unset):
    """

    id: str
    conversation_id: str
    entity_type: TrackedEntityTypeEnum
    entity_id: str
    title: str
    state: TrackedWorkStateEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    status: None | str | Unset = UNSET
    snapshot_hash: None | str | Unset = UNSET
    last_change_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    snapshot: None | TrackedWorkSnapshot | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.tracked_work_snapshot import TrackedWorkSnapshot  # noqa: PLC0415

        id = self.id

        conversation_id = self.conversation_id

        entity_type = self.entity_type.value

        entity_id = self.entity_id

        title = self.title

        state = self.state.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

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

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        else:
            status = self.status

        snapshot_hash: None | str | Unset
        if isinstance(self.snapshot_hash, Unset):
            snapshot_hash = UNSET
        else:
            snapshot_hash = self.snapshot_hash

        last_change_utc: None | str | Unset
        if isinstance(self.last_change_utc, Unset):
            last_change_utc = UNSET
        elif isinstance(self.last_change_utc, datetime.datetime):
            last_change_utc = utc_text(self.last_change_utc)
        else:
            last_change_utc = self.last_change_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        snapshot: dict[str, Any] | None | Unset
        if isinstance(self.snapshot, Unset):
            snapshot = UNSET
        elif isinstance(self.snapshot, TrackedWorkSnapshot):
            snapshot = self.snapshot.to_dict()
        else:
            snapshot = self.snapshot

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "ConversationId": conversation_id,
                "EntityType": entity_type,
                "EntityId": entity_id,
                "Title": title,
                "State": state,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if status is not UNSET:
            field_dict["Status"] = status
        if snapshot_hash is not UNSET:
            field_dict["SnapshotHash"] = snapshot_hash
        if last_change_utc is not UNSET:
            field_dict["LastChangeUtc"] = last_change_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if snapshot is not UNSET:
            field_dict["Snapshot"] = snapshot
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.tracked_work_snapshot import TrackedWorkSnapshot  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        conversation_id = d.pop("ConversationId")

        entity_type = TrackedEntityTypeEnum(d.pop("EntityType"))

        entity_id = d.pop("EntityId")

        title = d.pop("Title")

        state = TrackedWorkStateEnum(d.pop("State"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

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

        def _parse_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_snapshot_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        snapshot_hash = _parse_snapshot_hash(d.pop("SnapshotHash", UNSET))

        def _parse_last_change_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_change_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_change_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_change_utc = _parse_last_change_utc(d.pop("LastChangeUtc", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        def _parse_snapshot(data: object) -> None | TrackedWorkSnapshot | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                snapshot_type_0 = TrackedWorkSnapshot.from_dict(data)

                return snapshot_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TrackedWorkSnapshot | Unset, data)

        snapshot = _parse_snapshot(d.pop("Snapshot", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        tracked_work = cls(
            id=id,
            conversation_id=conversation_id,
            entity_type=entity_type,
            entity_id=entity_id,
            title=title,
            state=state,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            status=status,
            snapshot_hash=snapshot_hash,
            last_change_utc=last_change_utc,
            completed_utc=completed_utc,
            snapshot=snapshot,
            employee_id=employee_id,
            lineage_id=lineage_id,
        )

        tracked_work.additional_properties = d
        return tracked_work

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
