from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_phase_enum import BlackBoxPhaseEnum
from ..models.black_box_self_healable_enum import BlackBoxSelfHealableEnum
from ..models.black_box_severity_enum import BlackBoxSeverityEnum
from ..models.black_box_step_enum import BlackBoxStepEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.black_box_proposed_change import BlackBoxProposedChange


T = TypeVar("T", bound="BlackBoxResilienceGap")

_WIRE_NAMES = camel_names(
    "Fingerprint",
    "Phase",
    "Step",
    "Occurrences",
    "OpenCount",
    "FirstSeenUtc",
    "LastSeenUtc",
    "ArmadaVersions",
    "Severity",
    "SelfHealable",
    "Suspected",
    "RuleIds",
    "FailureKind",
    "LatestEntryId",
    "LatestMissionId",
    "LatestMissionTitle",
    "VesselName",
    "TopProposedChange",
    "DetectionGap",
)


@_attrs_define
class BlackBoxResilienceGap:
    """
    Attributes:
        fingerprint (str):
        phase (BlackBoxPhaseEnum):
        step (BlackBoxStepEnum):
        occurrences (int):
        open_count (int):
        first_seen_utc (datetime.datetime):
        last_seen_utc (datetime.datetime):
        armada_versions (list[str]):
        severity (BlackBoxSeverityEnum):
        self_healable (BlackBoxSelfHealableEnum):
        suspected (bool):
        rule_ids (list[str]):
        failure_kind (MissionFailureKindEnum | None | Unset):
        latest_entry_id (None | str | Unset):
        latest_mission_id (None | str | Unset):
        latest_mission_title (None | str | Unset):
        vessel_name (None | str | Unset):
        top_proposed_change (BlackBoxProposedChange | None | Unset):
        detection_gap (None | str | Unset):
    """

    fingerprint: str
    phase: BlackBoxPhaseEnum
    step: BlackBoxStepEnum
    occurrences: int
    open_count: int
    first_seen_utc: datetime.datetime
    last_seen_utc: datetime.datetime
    armada_versions: list[str]
    severity: BlackBoxSeverityEnum
    self_healable: BlackBoxSelfHealableEnum
    suspected: bool
    rule_ids: list[str]
    failure_kind: MissionFailureKindEnum | None | Unset = UNSET
    latest_entry_id: None | str | Unset = UNSET
    latest_mission_id: None | str | Unset = UNSET
    latest_mission_title: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    top_proposed_change: BlackBoxProposedChange | None | Unset = UNSET
    detection_gap: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_proposed_change import BlackBoxProposedChange  # noqa: PLC0415

        fingerprint = self.fingerprint

        phase = self.phase.value

        step = self.step.value

        occurrences = self.occurrences

        open_count = self.open_count

        first_seen_utc = utc_text(self.first_seen_utc)

        last_seen_utc = utc_text(self.last_seen_utc)

        armada_versions = self.armada_versions

        severity = self.severity.value

        self_healable = self.self_healable.value

        suspected = self.suspected

        rule_ids = self.rule_ids

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        elif isinstance(self.failure_kind, MissionFailureKindEnum):
            failure_kind = self.failure_kind.value
        else:
            failure_kind = self.failure_kind

        latest_entry_id: None | str | Unset
        if isinstance(self.latest_entry_id, Unset):
            latest_entry_id = UNSET
        else:
            latest_entry_id = self.latest_entry_id

        latest_mission_id: None | str | Unset
        if isinstance(self.latest_mission_id, Unset):
            latest_mission_id = UNSET
        else:
            latest_mission_id = self.latest_mission_id

        latest_mission_title: None | str | Unset
        if isinstance(self.latest_mission_title, Unset):
            latest_mission_title = UNSET
        else:
            latest_mission_title = self.latest_mission_title

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        top_proposed_change: dict[str, Any] | None | Unset
        if isinstance(self.top_proposed_change, Unset):
            top_proposed_change = UNSET
        elif isinstance(self.top_proposed_change, BlackBoxProposedChange):
            top_proposed_change = self.top_proposed_change.to_dict()
        else:
            top_proposed_change = self.top_proposed_change

        detection_gap: None | str | Unset
        if isinstance(self.detection_gap, Unset):
            detection_gap = UNSET
        else:
            detection_gap = self.detection_gap

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Fingerprint": fingerprint,
                "Phase": phase,
                "Step": step,
                "Occurrences": occurrences,
                "OpenCount": open_count,
                "FirstSeenUtc": first_seen_utc,
                "LastSeenUtc": last_seen_utc,
                "ArmadaVersions": armada_versions,
                "Severity": severity,
                "SelfHealable": self_healable,
                "Suspected": suspected,
                "RuleIds": rule_ids,
            }
        )
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if latest_entry_id is not UNSET:
            field_dict["LatestEntryId"] = latest_entry_id
        if latest_mission_id is not UNSET:
            field_dict["LatestMissionId"] = latest_mission_id
        if latest_mission_title is not UNSET:
            field_dict["LatestMissionTitle"] = latest_mission_title
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if top_proposed_change is not UNSET:
            field_dict["TopProposedChange"] = top_proposed_change
        if detection_gap is not UNSET:
            field_dict["DetectionGap"] = detection_gap

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_proposed_change import BlackBoxProposedChange  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        fingerprint = d.pop("Fingerprint")

        phase = BlackBoxPhaseEnum(d.pop("Phase"))

        step = BlackBoxStepEnum(d.pop("Step"))

        occurrences = d.pop("Occurrences")

        open_count = d.pop("OpenCount")

        first_seen_utc = datetime.datetime.fromisoformat(d.pop("FirstSeenUtc"))

        last_seen_utc = datetime.datetime.fromisoformat(d.pop("LastSeenUtc"))

        armada_versions = cast(list[str], d.pop("ArmadaVersions"))

        severity = BlackBoxSeverityEnum(d.pop("Severity"))

        self_healable = BlackBoxSelfHealableEnum(d.pop("SelfHealable"))

        suspected = d.pop("Suspected")

        rule_ids = cast(list[str], d.pop("RuleIds"))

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

        def _parse_latest_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        latest_entry_id = _parse_latest_entry_id(d.pop("LatestEntryId", UNSET))

        def _parse_latest_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        latest_mission_id = _parse_latest_mission_id(d.pop("LatestMissionId", UNSET))

        def _parse_latest_mission_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        latest_mission_title = _parse_latest_mission_title(d.pop("LatestMissionTitle", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_top_proposed_change(data: object) -> BlackBoxProposedChange | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                top_proposed_change_type_0 = BlackBoxProposedChange.from_dict(data)

                return top_proposed_change_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxProposedChange | None | Unset, data)

        top_proposed_change = _parse_top_proposed_change(d.pop("TopProposedChange", UNSET))

        def _parse_detection_gap(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detection_gap = _parse_detection_gap(d.pop("DetectionGap", UNSET))

        black_box_resilience_gap = cls(
            fingerprint=fingerprint,
            phase=phase,
            step=step,
            occurrences=occurrences,
            open_count=open_count,
            first_seen_utc=first_seen_utc,
            last_seen_utc=last_seen_utc,
            armada_versions=armada_versions,
            severity=severity,
            self_healable=self_healable,
            suspected=suspected,
            rule_ids=rule_ids,
            failure_kind=failure_kind,
            latest_entry_id=latest_entry_id,
            latest_mission_id=latest_mission_id,
            latest_mission_title=latest_mission_title,
            vessel_name=vessel_name,
            top_proposed_change=top_proposed_change,
            detection_gap=detection_gap,
        )

        black_box_resilience_gap.additional_properties = d
        return black_box_resilience_gap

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
