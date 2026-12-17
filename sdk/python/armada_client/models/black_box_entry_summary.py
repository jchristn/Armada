from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_capture_mode_enum import BlackBoxCaptureModeEnum
from ..models.black_box_phase_enum import BlackBoxPhaseEnum
from ..models.black_box_resolution_enum import BlackBoxResolutionEnum
from ..models.black_box_state_enum import BlackBoxStateEnum
from ..models.black_box_step_enum import BlackBoxStepEnum
from ..models.black_box_subject_type_enum import BlackBoxSubjectTypeEnum
from ..models.black_box_triage_enum import BlackBoxTriageEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxEntrySummary")

_WIRE_NAMES = camel_names(
    "Id",
    "SubjectType",
    "Attempt",
    "IsCurrent",
    "Phase",
    "Step",
    "Triage",
    "CaptureMode",
    "State",
    "Resolution",
    "Pinned",
    "TotalBytes",
    "ObjectCount",
    "CreatedUtc",
    "MissionId",
    "VoyageId",
    "VesselId",
    "CaptainId",
    "MissionTitle",
    "VesselName",
    "FailureKind",
    "StatusBefore",
    "StatusAfter",
    "Fingerprint",
    "ReasonExcerpt",
    "ExpiresUtc",
)


@_attrs_define
class BlackBoxEntrySummary:
    """
    Attributes:
        id (str):
        subject_type (BlackBoxSubjectTypeEnum):
        attempt (int):
        is_current (bool):
        phase (BlackBoxPhaseEnum):
        step (BlackBoxStepEnum):
        triage (BlackBoxTriageEnum):
        capture_mode (BlackBoxCaptureModeEnum):
        state (BlackBoxStateEnum):
        resolution (BlackBoxResolutionEnum):
        pinned (bool):
        total_bytes (int):
        object_count (int):
        created_utc (datetime.datetime):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        vessel_id (None | str | Unset):
        captain_id (None | str | Unset):
        mission_title (None | str | Unset):
        vessel_name (None | str | Unset):
        failure_kind (MissionFailureKindEnum | None | Unset):
        status_before (None | str | Unset):
        status_after (None | str | Unset):
        fingerprint (None | str | Unset):
        reason_excerpt (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
    """

    id: str
    subject_type: BlackBoxSubjectTypeEnum
    attempt: int
    is_current: bool
    phase: BlackBoxPhaseEnum
    step: BlackBoxStepEnum
    triage: BlackBoxTriageEnum
    capture_mode: BlackBoxCaptureModeEnum
    state: BlackBoxStateEnum
    resolution: BlackBoxResolutionEnum
    pinned: bool
    total_bytes: int
    object_count: int
    created_utc: datetime.datetime
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    mission_title: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    failure_kind: MissionFailureKindEnum | None | Unset = UNSET
    status_before: None | str | Unset = UNSET
    status_after: None | str | Unset = UNSET
    fingerprint: None | str | Unset = UNSET
    reason_excerpt: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        subject_type = self.subject_type.value

        attempt = self.attempt

        is_current = self.is_current

        phase = self.phase.value

        step = self.step.value

        triage = self.triage.value

        capture_mode = self.capture_mode.value

        state = self.state.value

        resolution = self.resolution.value

        pinned = self.pinned

        total_bytes = self.total_bytes

        object_count = self.object_count

        created_utc = utc_text(self.created_utc)

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        mission_title: None | str | Unset
        if isinstance(self.mission_title, Unset):
            mission_title = UNSET
        else:
            mission_title = self.mission_title

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        elif isinstance(self.failure_kind, MissionFailureKindEnum):
            failure_kind = self.failure_kind.value
        else:
            failure_kind = self.failure_kind

        status_before: None | str | Unset
        if isinstance(self.status_before, Unset):
            status_before = UNSET
        else:
            status_before = self.status_before

        status_after: None | str | Unset
        if isinstance(self.status_after, Unset):
            status_after = UNSET
        else:
            status_after = self.status_after

        fingerprint: None | str | Unset
        if isinstance(self.fingerprint, Unset):
            fingerprint = UNSET
        else:
            fingerprint = self.fingerprint

        reason_excerpt: None | str | Unset
        if isinstance(self.reason_excerpt, Unset):
            reason_excerpt = UNSET
        else:
            reason_excerpt = self.reason_excerpt

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "SubjectType": subject_type,
                "Attempt": attempt,
                "IsCurrent": is_current,
                "Phase": phase,
                "Step": step,
                "Triage": triage,
                "CaptureMode": capture_mode,
                "State": state,
                "Resolution": resolution,
                "Pinned": pinned,
                "TotalBytes": total_bytes,
                "ObjectCount": object_count,
                "CreatedUtc": created_utc,
            }
        )
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if mission_title is not UNSET:
            field_dict["MissionTitle"] = mission_title
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if status_before is not UNSET:
            field_dict["StatusBefore"] = status_before
        if status_after is not UNSET:
            field_dict["StatusAfter"] = status_after
        if fingerprint is not UNSET:
            field_dict["Fingerprint"] = fingerprint
        if reason_excerpt is not UNSET:
            field_dict["ReasonExcerpt"] = reason_excerpt
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        subject_type = BlackBoxSubjectTypeEnum(d.pop("SubjectType"))

        attempt = d.pop("Attempt")

        is_current = d.pop("IsCurrent")

        phase = BlackBoxPhaseEnum(d.pop("Phase"))

        step = BlackBoxStepEnum(d.pop("Step"))

        triage = BlackBoxTriageEnum(d.pop("Triage"))

        capture_mode = BlackBoxCaptureModeEnum(d.pop("CaptureMode"))

        state = BlackBoxStateEnum(d.pop("State"))

        resolution = BlackBoxResolutionEnum(d.pop("Resolution"))

        pinned = d.pop("Pinned")

        total_bytes = d.pop("TotalBytes")

        object_count = d.pop("ObjectCount")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_mission_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_title = _parse_mission_title(d.pop("MissionTitle", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_failure_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                failure_kind_type_0 = MissionFailureKindEnum(data)

                return failure_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        failure_kind = _parse_failure_kind(d.pop("FailureKind", UNSET))

        def _parse_status_before(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status_before = _parse_status_before(d.pop("StatusBefore", UNSET))

        def _parse_status_after(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status_after = _parse_status_after(d.pop("StatusAfter", UNSET))

        def _parse_fingerprint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fingerprint = _parse_fingerprint(d.pop("Fingerprint", UNSET))

        def _parse_reason_excerpt(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason_excerpt = _parse_reason_excerpt(d.pop("ReasonExcerpt", UNSET))

        def _parse_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        expires_utc = _parse_expires_utc(d.pop("ExpiresUtc", UNSET))

        black_box_entry_summary = cls(
            id=id,
            subject_type=subject_type,
            attempt=attempt,
            is_current=is_current,
            phase=phase,
            step=step,
            triage=triage,
            capture_mode=capture_mode,
            state=state,
            resolution=resolution,
            pinned=pinned,
            total_bytes=total_bytes,
            object_count=object_count,
            created_utc=created_utc,
            mission_id=mission_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            mission_title=mission_title,
            vessel_name=vessel_name,
            failure_kind=failure_kind,
            status_before=status_before,
            status_after=status_after,
            fingerprint=fingerprint,
            reason_excerpt=reason_excerpt,
            expires_utc=expires_utc,
        )

        black_box_entry_summary.additional_properties = d
        return black_box_entry_summary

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
