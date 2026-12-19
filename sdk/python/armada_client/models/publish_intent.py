from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.publish_intent_state_enum import PublishIntentStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.publish_intent_part import PublishIntentPart


T = TypeVar("T", bound="PublishIntent")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "RegistryId",
    "Package",
    "Version",
    "ReleaseId",
    "State",
    "AlreadyPublished",
    "Attempts",
    "CreatedUtc",
    "LastUpdateUtc",
    "Parts",
    "MayHavePushed",
    "VesselId",
    "ClaimKey",
    "LineageId",
    "EmployeeId",
    "MissionId",
    "ExpectedDigest",
    "RegistryDigest",
    "PushStartedUtc",
    "PushedUtc",
    "ConfirmedUtc",
    "Reason",
)


@_attrs_define
class PublishIntent:
    """
    Attributes:
        id (str):
        tenant_id (str):
        registry_id (str):
        package (str):
        version (str):
        release_id (str):
        state (PublishIntentStateEnum):
        already_published (bool):
        attempts (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        parts (list[PublishIntentPart]):
        may_have_pushed (bool):
        vessel_id (None | str | Unset):
        claim_key (None | str | Unset):
        lineage_id (None | str | Unset):
        employee_id (None | str | Unset):
        mission_id (None | str | Unset):
        expected_digest (None | str | Unset):
        registry_digest (None | str | Unset):
        push_started_utc (datetime.datetime | None | Unset):
        pushed_utc (datetime.datetime | None | Unset):
        confirmed_utc (datetime.datetime | None | Unset):
        reason (None | str | Unset):
    """

    id: str
    tenant_id: str
    registry_id: str
    package: str
    version: str
    release_id: str
    state: PublishIntentStateEnum
    already_published: bool
    attempts: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    parts: list[PublishIntentPart]
    may_have_pushed: bool
    vessel_id: None | str | Unset = UNSET
    claim_key: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    expected_digest: None | str | Unset = UNSET
    registry_digest: None | str | Unset = UNSET
    push_started_utc: datetime.datetime | None | Unset = UNSET
    pushed_utc: datetime.datetime | None | Unset = UNSET
    confirmed_utc: datetime.datetime | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        registry_id = self.registry_id

        package = self.package

        version = self.version

        release_id = self.release_id

        state = self.state.value

        already_published = self.already_published

        attempts = self.attempts

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        parts = []
        for parts_item_data in self.parts:
            parts_item = parts_item_data.to_dict()
            parts.append(parts_item)

        may_have_pushed = self.may_have_pushed

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        claim_key: None | str | Unset
        if isinstance(self.claim_key, Unset):
            claim_key = UNSET
        else:
            claim_key = self.claim_key

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        expected_digest: None | str | Unset
        if isinstance(self.expected_digest, Unset):
            expected_digest = UNSET
        else:
            expected_digest = self.expected_digest

        registry_digest: None | str | Unset
        if isinstance(self.registry_digest, Unset):
            registry_digest = UNSET
        else:
            registry_digest = self.registry_digest

        push_started_utc: None | str | Unset
        if isinstance(self.push_started_utc, Unset):
            push_started_utc = UNSET
        elif isinstance(self.push_started_utc, datetime.datetime):
            push_started_utc = utc_text(self.push_started_utc)
        else:
            push_started_utc = self.push_started_utc

        pushed_utc: None | str | Unset
        if isinstance(self.pushed_utc, Unset):
            pushed_utc = UNSET
        elif isinstance(self.pushed_utc, datetime.datetime):
            pushed_utc = utc_text(self.pushed_utc)
        else:
            pushed_utc = self.pushed_utc

        confirmed_utc: None | str | Unset
        if isinstance(self.confirmed_utc, Unset):
            confirmed_utc = UNSET
        elif isinstance(self.confirmed_utc, datetime.datetime):
            confirmed_utc = utc_text(self.confirmed_utc)
        else:
            confirmed_utc = self.confirmed_utc

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "RegistryId": registry_id,
                "Package": package,
                "Version": version,
                "ReleaseId": release_id,
                "State": state,
                "AlreadyPublished": already_published,
                "Attempts": attempts,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "Parts": parts,
                "MayHavePushed": may_have_pushed,
            }
        )
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if claim_key is not UNSET:
            field_dict["ClaimKey"] = claim_key
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if expected_digest is not UNSET:
            field_dict["ExpectedDigest"] = expected_digest
        if registry_digest is not UNSET:
            field_dict["RegistryDigest"] = registry_digest
        if push_started_utc is not UNSET:
            field_dict["PushStartedUtc"] = push_started_utc
        if pushed_utc is not UNSET:
            field_dict["PushedUtc"] = pushed_utc
        if confirmed_utc is not UNSET:
            field_dict["ConfirmedUtc"] = confirmed_utc
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.publish_intent_part import PublishIntentPart  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        registry_id = d.pop("RegistryId")

        package = d.pop("Package")

        version = d.pop("Version")

        release_id = d.pop("ReleaseId")

        state = PublishIntentStateEnum(d.pop("State"))

        already_published = d.pop("AlreadyPublished")

        attempts = d.pop("Attempts")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        parts = []
        _parts = d.pop("Parts")
        for parts_item_data in _parts:
            parts_item = PublishIntentPart.from_dict(parts_item_data)

            parts.append(parts_item)

        may_have_pushed = d.pop("MayHavePushed")

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_claim_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        claim_key = _parse_claim_key(d.pop("ClaimKey", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_expected_digest(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        expected_digest = _parse_expected_digest(d.pop("ExpectedDigest", UNSET))

        def _parse_registry_digest(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        registry_digest = _parse_registry_digest(d.pop("RegistryDigest", UNSET))

        def _parse_push_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                push_started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return push_started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        push_started_utc = _parse_push_started_utc(d.pop("PushStartedUtc", UNSET))

        def _parse_pushed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                pushed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return pushed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        pushed_utc = _parse_pushed_utc(d.pop("PushedUtc", UNSET))

        def _parse_confirmed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                confirmed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return confirmed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        confirmed_utc = _parse_confirmed_utc(d.pop("ConfirmedUtc", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        publish_intent = cls(
            id=id,
            tenant_id=tenant_id,
            registry_id=registry_id,
            package=package,
            version=version,
            release_id=release_id,
            state=state,
            already_published=already_published,
            attempts=attempts,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            parts=parts,
            may_have_pushed=may_have_pushed,
            vessel_id=vessel_id,
            claim_key=claim_key,
            lineage_id=lineage_id,
            employee_id=employee_id,
            mission_id=mission_id,
            expected_digest=expected_digest,
            registry_digest=registry_digest,
            push_started_utc=push_started_utc,
            pushed_utc=pushed_utc,
            confirmed_utc=confirmed_utc,
            reason=reason,
        )

        publish_intent.additional_properties = d
        return publish_intent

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
