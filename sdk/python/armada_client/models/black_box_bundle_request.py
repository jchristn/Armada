from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_bundle_format_enum import BlackBoxBundleFormatEnum
from ..models.black_box_capture_mode_enum import BlackBoxCaptureModeEnum
from ..models.black_box_phase_enum import BlackBoxPhaseEnum
from ..models.black_box_resolution_enum import BlackBoxResolutionEnum
from ..models.black_box_state_enum import BlackBoxStateEnum
from ..models.black_box_step_enum import BlackBoxStepEnum
from ..models.black_box_subject_type_enum import BlackBoxSubjectTypeEnum
from ..models.black_box_triage_enum import BlackBoxTriageEnum
from ..models.enumeration_order_enum import EnumerationOrderEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..models.mission_wait_gate_enum import MissionWaitGateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxBundleRequest")

_WIRE_NAMES = camel_names(
    "Max",
    "Format",
    "RedactHosts",
    "AllFailures",
    "SubjectType",
    "Phase",
    "Step",
    "Kind",
    "Triage",
    "Resolution",
    "State",
    "CaptureMode",
    "Fingerprint",
    "Pinned",
    "IsCurrent",
    "HarborId",
    "Path",
    "ResilienceScope",
    "Order",
    "CreatedAfter",
    "CreatedBefore",
    "UpdatedAfter",
    "UpdatedBefore",
    "Status",
    "FleetId",
    "VesselId",
    "CaptainId",
    "Employee",
    "VoyageId",
    "MissionId",
    "EventType",
    "SignalType",
    "ToCaptainId",
    "UnreadOnly",
    "ParentMissionId",
    "RootsOnly",
    "WaitingGate",
    "MaxConcurrency",
    "LoginId",
    "LineageId",
    "ConversationId",
    "UserId",
    "TenantId",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class BlackBoxBundleRequest:
    """
    Attributes:
        max_ (int | Unset):
        format_ (BlackBoxBundleFormatEnum | Unset):
        redact_hosts (bool | Unset):
        all_failures (bool | Unset):
        subject_type (BlackBoxSubjectTypeEnum | None | Unset):
        phase (BlackBoxPhaseEnum | None | Unset):
        step (BlackBoxStepEnum | None | Unset):
        kind (MissionFailureKindEnum | None | Unset):
        triage (BlackBoxTriageEnum | None | Unset):
        resolution (BlackBoxResolutionEnum | None | Unset):
        state (BlackBoxStateEnum | None | Unset):
        capture_mode (BlackBoxCaptureModeEnum | None | Unset):
        fingerprint (None | str | Unset):
        pinned (bool | None | Unset):
        is_current (bool | None | Unset):
        harbor_id (None | str | Unset):
        path (None | str | Unset):
        resilience_scope (bool | None | Unset):
        order (EnumerationOrderEnum | Unset):
        created_after (datetime.datetime | None | Unset):
        created_before (datetime.datetime | None | Unset):
        updated_after (datetime.datetime | None | Unset):
        updated_before (datetime.datetime | None | Unset):
        status (None | str | Unset):
        fleet_id (None | str | Unset):
        vessel_id (None | str | Unset):
        captain_id (None | str | Unset):
        employee (None | str | Unset):
        voyage_id (None | str | Unset):
        mission_id (None | str | Unset):
        event_type (None | str | Unset):
        signal_type (None | str | Unset):
        to_captain_id (None | str | Unset):
        unread_only (bool | None | Unset):
        parent_mission_id (None | str | Unset):
        roots_only (bool | None | Unset):
        waiting_gate (MissionWaitGateEnum | None | Unset):
        max_concurrency (int | None | Unset):
        login_id (None | str | Unset):
        lineage_id (None | str | Unset):
        conversation_id (None | str | Unset):
        user_id (None | str | Unset):
        tenant_id (None | str | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    max_: int | Unset = UNSET
    format_: BlackBoxBundleFormatEnum | Unset = UNSET
    redact_hosts: bool | Unset = UNSET
    all_failures: bool | Unset = UNSET
    subject_type: BlackBoxSubjectTypeEnum | None | Unset = UNSET
    phase: BlackBoxPhaseEnum | None | Unset = UNSET
    step: BlackBoxStepEnum | None | Unset = UNSET
    kind: MissionFailureKindEnum | None | Unset = UNSET
    triage: BlackBoxTriageEnum | None | Unset = UNSET
    resolution: BlackBoxResolutionEnum | None | Unset = UNSET
    state: BlackBoxStateEnum | None | Unset = UNSET
    capture_mode: BlackBoxCaptureModeEnum | None | Unset = UNSET
    fingerprint: None | str | Unset = UNSET
    pinned: bool | None | Unset = UNSET
    is_current: bool | None | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    path: None | str | Unset = UNSET
    resilience_scope: bool | None | Unset = UNSET
    order: EnumerationOrderEnum | Unset = UNSET
    created_after: datetime.datetime | None | Unset = UNSET
    created_before: datetime.datetime | None | Unset = UNSET
    updated_after: datetime.datetime | None | Unset = UNSET
    updated_before: datetime.datetime | None | Unset = UNSET
    status: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    employee: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    event_type: None | str | Unset = UNSET
    signal_type: None | str | Unset = UNSET
    to_captain_id: None | str | Unset = UNSET
    unread_only: bool | None | Unset = UNSET
    parent_mission_id: None | str | Unset = UNSET
    roots_only: bool | None | Unset = UNSET
    waiting_gate: MissionWaitGateEnum | None | Unset = UNSET
    max_concurrency: int | None | Unset = UNSET
    login_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    conversation_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        max_ = self.max_

        format_: str | Unset = UNSET
        if not isinstance(self.format_, Unset):
            format_ = self.format_.value

        redact_hosts = self.redact_hosts

        all_failures = self.all_failures

        subject_type: None | str | Unset
        if isinstance(self.subject_type, Unset):
            subject_type = UNSET
        elif isinstance(self.subject_type, BlackBoxSubjectTypeEnum):
            subject_type = self.subject_type.value
        else:
            subject_type = self.subject_type

        phase: None | str | Unset
        if isinstance(self.phase, Unset):
            phase = UNSET
        elif isinstance(self.phase, BlackBoxPhaseEnum):
            phase = self.phase.value
        else:
            phase = self.phase

        step: None | str | Unset
        if isinstance(self.step, Unset):
            step = UNSET
        elif isinstance(self.step, BlackBoxStepEnum):
            step = self.step.value
        else:
            step = self.step

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, MissionFailureKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        triage: None | str | Unset
        if isinstance(self.triage, Unset):
            triage = UNSET
        elif isinstance(self.triage, BlackBoxTriageEnum):
            triage = self.triage.value
        else:
            triage = self.triage

        resolution: None | str | Unset
        if isinstance(self.resolution, Unset):
            resolution = UNSET
        elif isinstance(self.resolution, BlackBoxResolutionEnum):
            resolution = self.resolution.value
        else:
            resolution = self.resolution

        state: None | str | Unset
        if isinstance(self.state, Unset):
            state = UNSET
        elif isinstance(self.state, BlackBoxStateEnum):
            state = self.state.value
        else:
            state = self.state

        capture_mode: None | str | Unset
        if isinstance(self.capture_mode, Unset):
            capture_mode = UNSET
        elif isinstance(self.capture_mode, BlackBoxCaptureModeEnum):
            capture_mode = self.capture_mode.value
        else:
            capture_mode = self.capture_mode

        fingerprint: None | str | Unset
        if isinstance(self.fingerprint, Unset):
            fingerprint = UNSET
        else:
            fingerprint = self.fingerprint

        pinned: bool | None | Unset
        if isinstance(self.pinned, Unset):
            pinned = UNSET
        else:
            pinned = self.pinned

        is_current: bool | None | Unset
        if isinstance(self.is_current, Unset):
            is_current = UNSET
        else:
            is_current = self.is_current

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        path: None | str | Unset
        if isinstance(self.path, Unset):
            path = UNSET
        else:
            path = self.path

        resilience_scope: bool | None | Unset
        if isinstance(self.resilience_scope, Unset):
            resilience_scope = UNSET
        else:
            resilience_scope = self.resilience_scope

        order: str | Unset = UNSET
        if not isinstance(self.order, Unset):
            order = self.order.value

        created_after: None | str | Unset
        if isinstance(self.created_after, Unset):
            created_after = UNSET
        elif isinstance(self.created_after, datetime.datetime):
            created_after = utc_text(self.created_after)
        else:
            created_after = self.created_after

        created_before: None | str | Unset
        if isinstance(self.created_before, Unset):
            created_before = UNSET
        elif isinstance(self.created_before, datetime.datetime):
            created_before = utc_text(self.created_before)
        else:
            created_before = self.created_before

        updated_after: None | str | Unset
        if isinstance(self.updated_after, Unset):
            updated_after = UNSET
        elif isinstance(self.updated_after, datetime.datetime):
            updated_after = utc_text(self.updated_after)
        else:
            updated_after = self.updated_after

        updated_before: None | str | Unset
        if isinstance(self.updated_before, Unset):
            updated_before = UNSET
        elif isinstance(self.updated_before, datetime.datetime):
            updated_before = utc_text(self.updated_before)
        else:
            updated_before = self.updated_before

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        else:
            status = self.status

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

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

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        event_type: None | str | Unset
        if isinstance(self.event_type, Unset):
            event_type = UNSET
        else:
            event_type = self.event_type

        signal_type: None | str | Unset
        if isinstance(self.signal_type, Unset):
            signal_type = UNSET
        else:
            signal_type = self.signal_type

        to_captain_id: None | str | Unset
        if isinstance(self.to_captain_id, Unset):
            to_captain_id = UNSET
        else:
            to_captain_id = self.to_captain_id

        unread_only: bool | None | Unset
        if isinstance(self.unread_only, Unset):
            unread_only = UNSET
        else:
            unread_only = self.unread_only

        parent_mission_id: None | str | Unset
        if isinstance(self.parent_mission_id, Unset):
            parent_mission_id = UNSET
        else:
            parent_mission_id = self.parent_mission_id

        roots_only: bool | None | Unset
        if isinstance(self.roots_only, Unset):
            roots_only = UNSET
        else:
            roots_only = self.roots_only

        waiting_gate: None | str | Unset
        if isinstance(self.waiting_gate, Unset):
            waiting_gate = UNSET
        elif isinstance(self.waiting_gate, MissionWaitGateEnum):
            waiting_gate = self.waiting_gate.value
        else:
            waiting_gate = self.waiting_gate

        max_concurrency: int | None | Unset
        if isinstance(self.max_concurrency, Unset):
            max_concurrency = UNSET
        else:
            max_concurrency = self.max_concurrency

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        conversation_id: None | str | Unset
        if isinstance(self.conversation_id, Unset):
            conversation_id = UNSET
        else:
            conversation_id = self.conversation_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if max_ is not UNSET:
            field_dict["Max"] = max_
        if format_ is not UNSET:
            field_dict["Format"] = format_
        if redact_hosts is not UNSET:
            field_dict["RedactHosts"] = redact_hosts
        if all_failures is not UNSET:
            field_dict["AllFailures"] = all_failures
        if subject_type is not UNSET:
            field_dict["SubjectType"] = subject_type
        if phase is not UNSET:
            field_dict["Phase"] = phase
        if step is not UNSET:
            field_dict["Step"] = step
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if triage is not UNSET:
            field_dict["Triage"] = triage
        if resolution is not UNSET:
            field_dict["Resolution"] = resolution
        if state is not UNSET:
            field_dict["State"] = state
        if capture_mode is not UNSET:
            field_dict["CaptureMode"] = capture_mode
        if fingerprint is not UNSET:
            field_dict["Fingerprint"] = fingerprint
        if pinned is not UNSET:
            field_dict["Pinned"] = pinned
        if is_current is not UNSET:
            field_dict["IsCurrent"] = is_current
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if path is not UNSET:
            field_dict["Path"] = path
        if resilience_scope is not UNSET:
            field_dict["ResilienceScope"] = resilience_scope
        if order is not UNSET:
            field_dict["Order"] = order
        if created_after is not UNSET:
            field_dict["CreatedAfter"] = created_after
        if created_before is not UNSET:
            field_dict["CreatedBefore"] = created_before
        if updated_after is not UNSET:
            field_dict["UpdatedAfter"] = updated_after
        if updated_before is not UNSET:
            field_dict["UpdatedBefore"] = updated_before
        if status is not UNSET:
            field_dict["Status"] = status
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if event_type is not UNSET:
            field_dict["EventType"] = event_type
        if signal_type is not UNSET:
            field_dict["SignalType"] = signal_type
        if to_captain_id is not UNSET:
            field_dict["ToCaptainId"] = to_captain_id
        if unread_only is not UNSET:
            field_dict["UnreadOnly"] = unread_only
        if parent_mission_id is not UNSET:
            field_dict["ParentMissionId"] = parent_mission_id
        if roots_only is not UNSET:
            field_dict["RootsOnly"] = roots_only
        if waiting_gate is not UNSET:
            field_dict["WaitingGate"] = waiting_gate
        if max_concurrency is not UNSET:
            field_dict["MaxConcurrency"] = max_concurrency
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if conversation_id is not UNSET:
            field_dict["ConversationId"] = conversation_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        max_ = d.pop("Max", UNSET)

        _format_ = d.pop("Format", UNSET)
        format_: BlackBoxBundleFormatEnum | Unset
        if isinstance(_format_, Unset):
            format_ = UNSET
        else:
            format_ = BlackBoxBundleFormatEnum(_format_)

        redact_hosts = d.pop("RedactHosts", UNSET)

        all_failures = d.pop("AllFailures", UNSET)

        def _parse_subject_type(data: object) -> BlackBoxSubjectTypeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                subject_type_type_0 = BlackBoxSubjectTypeEnum(data)

                return subject_type_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxSubjectTypeEnum | None | Unset, data)

        subject_type = _parse_subject_type(d.pop("SubjectType", UNSET))

        def _parse_phase(data: object) -> BlackBoxPhaseEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                phase_type_0 = BlackBoxPhaseEnum(data)

                return phase_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxPhaseEnum | None | Unset, data)

        phase = _parse_phase(d.pop("Phase", UNSET))

        def _parse_step(data: object) -> BlackBoxStepEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                step_type_0 = BlackBoxStepEnum(data)

                return step_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxStepEnum | None | Unset, data)

        step = _parse_step(d.pop("Step", UNSET))

        def _parse_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = MissionFailureKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_triage(data: object) -> BlackBoxTriageEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                triage_type_0 = BlackBoxTriageEnum(data)

                return triage_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxTriageEnum | None | Unset, data)

        triage = _parse_triage(d.pop("Triage", UNSET))

        def _parse_resolution(data: object) -> BlackBoxResolutionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                resolution_type_0 = BlackBoxResolutionEnum(data)

                return resolution_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxResolutionEnum | None | Unset, data)

        resolution = _parse_resolution(d.pop("Resolution", UNSET))

        def _parse_state(data: object) -> BlackBoxStateEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                state_type_0 = BlackBoxStateEnum(data)

                return state_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxStateEnum | None | Unset, data)

        state = _parse_state(d.pop("State", UNSET))

        def _parse_capture_mode(data: object) -> BlackBoxCaptureModeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                capture_mode_type_0 = BlackBoxCaptureModeEnum(data)

                return capture_mode_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxCaptureModeEnum | None | Unset, data)

        capture_mode = _parse_capture_mode(d.pop("CaptureMode", UNSET))

        def _parse_fingerprint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fingerprint = _parse_fingerprint(d.pop("Fingerprint", UNSET))

        def _parse_pinned(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        pinned = _parse_pinned(d.pop("Pinned", UNSET))

        def _parse_is_current(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        is_current = _parse_is_current(d.pop("IsCurrent", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        path = _parse_path(d.pop("Path", UNSET))

        def _parse_resilience_scope(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        resilience_scope = _parse_resilience_scope(d.pop("ResilienceScope", UNSET))

        _order = d.pop("Order", UNSET)
        order: EnumerationOrderEnum | Unset
        if isinstance(_order, Unset):
            order = UNSET
        else:
            order = EnumerationOrderEnum(_order)

        def _parse_created_after(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                created_after_type_0 = datetime.datetime.fromisoformat(data)

                return created_after_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        created_after = _parse_created_after(d.pop("CreatedAfter", UNSET))

        def _parse_created_before(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                created_before_type_0 = datetime.datetime.fromisoformat(data)

                return created_before_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        created_before = _parse_created_before(d.pop("CreatedBefore", UNSET))

        def _parse_updated_after(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                updated_after_type_0 = datetime.datetime.fromisoformat(data)

                return updated_after_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        updated_after = _parse_updated_after(d.pop("UpdatedAfter", UNSET))

        def _parse_updated_before(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                updated_before_type_0 = datetime.datetime.fromisoformat(data)

                return updated_before_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        updated_before = _parse_updated_before(d.pop("UpdatedBefore", UNSET))

        def _parse_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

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

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_event_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        event_type = _parse_event_type(d.pop("EventType", UNSET))

        def _parse_signal_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        signal_type = _parse_signal_type(d.pop("SignalType", UNSET))

        def _parse_to_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        to_captain_id = _parse_to_captain_id(d.pop("ToCaptainId", UNSET))

        def _parse_unread_only(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        unread_only = _parse_unread_only(d.pop("UnreadOnly", UNSET))

        def _parse_parent_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_mission_id = _parse_parent_mission_id(d.pop("ParentMissionId", UNSET))

        def _parse_roots_only(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        roots_only = _parse_roots_only(d.pop("RootsOnly", UNSET))

        def _parse_waiting_gate(data: object) -> MissionWaitGateEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                waiting_gate_type_0 = MissionWaitGateEnum(data)

                return waiting_gate_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionWaitGateEnum | None | Unset, data)

        waiting_gate = _parse_waiting_gate(d.pop("WaitingGate", UNSET))

        def _parse_max_concurrency(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_concurrency = _parse_max_concurrency(d.pop("MaxConcurrency", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conversation_id = _parse_conversation_id(d.pop("ConversationId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        black_box_bundle_request = cls(
            max_=max_,
            format_=format_,
            redact_hosts=redact_hosts,
            all_failures=all_failures,
            subject_type=subject_type,
            phase=phase,
            step=step,
            kind=kind,
            triage=triage,
            resolution=resolution,
            state=state,
            capture_mode=capture_mode,
            fingerprint=fingerprint,
            pinned=pinned,
            is_current=is_current,
            harbor_id=harbor_id,
            path=path,
            resilience_scope=resilience_scope,
            order=order,
            created_after=created_after,
            created_before=created_before,
            updated_after=updated_after,
            updated_before=updated_before,
            status=status,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            employee=employee,
            voyage_id=voyage_id,
            mission_id=mission_id,
            event_type=event_type,
            signal_type=signal_type,
            to_captain_id=to_captain_id,
            unread_only=unread_only,
            parent_mission_id=parent_mission_id,
            roots_only=roots_only,
            waiting_gate=waiting_gate,
            max_concurrency=max_concurrency,
            login_id=login_id,
            lineage_id=lineage_id,
            conversation_id=conversation_id,
            user_id=user_id,
            tenant_id=tenant_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        black_box_bundle_request.additional_properties = d
        return black_box_bundle_request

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
