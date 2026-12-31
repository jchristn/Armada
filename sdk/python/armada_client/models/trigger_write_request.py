from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..models.duty_enum import DutyEnum
from ..models.trigger_intake_action_enum import TriggerIntakeActionEnum
from ..models.trigger_kind_enum import TriggerKindEnum
from ..models.trigger_target_kind_enum import TriggerTargetKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.trigger_label_mapping_input import TriggerLabelMappingInput


T = TypeVar("T", bound="TriggerWriteRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Kind",
    "Enabled",
    "TargetKind",
    "Employee",
    "StandingOrderId",
    "Pipeline",
    "WorkEmployee",
    "WorkDuty",
    "VesselId",
    "IntakeAction",
    "AuthorityKinds",
    "EventTypes",
    "Filter",
    "ChatLinkId",
    "ChatSender",
    "LabelMappings",
    "RatePerMinute",
    "RotateSecret",
)


@_attrs_define
class TriggerWriteRequest:
    """
    Attributes:
        name (None | str | Unset):
        kind (None | TriggerKindEnum | Unset):
        enabled (bool | None | Unset):
        target_kind (None | TriggerTargetKindEnum | Unset):
        employee (None | str | Unset):
        standing_order_id (None | str | Unset):
        pipeline (None | str | Unset):
        work_employee (None | str | Unset):
        work_duty (DutyEnum | None | Unset):
        vessel_id (None | str | Unset):
        intake_action (None | TriggerIntakeActionEnum | Unset):
        authority_kinds (list[AuthorityKindEnum] | None | Unset):
        event_types (list[str] | None | Unset):
        filter_ (None | str | Unset):
        chat_link_id (None | str | Unset):
        chat_sender (None | str | Unset):
        label_mappings (list[TriggerLabelMappingInput] | None | Unset):
        rate_per_minute (int | None | Unset):
        rotate_secret (bool | Unset):
    """

    name: None | str | Unset = UNSET
    kind: None | TriggerKindEnum | Unset = UNSET
    enabled: bool | None | Unset = UNSET
    target_kind: None | TriggerTargetKindEnum | Unset = UNSET
    employee: None | str | Unset = UNSET
    standing_order_id: None | str | Unset = UNSET
    pipeline: None | str | Unset = UNSET
    work_employee: None | str | Unset = UNSET
    work_duty: DutyEnum | None | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    intake_action: None | TriggerIntakeActionEnum | Unset = UNSET
    authority_kinds: list[AuthorityKindEnum] | None | Unset = UNSET
    event_types: list[str] | None | Unset = UNSET
    filter_: None | str | Unset = UNSET
    chat_link_id: None | str | Unset = UNSET
    chat_sender: None | str | Unset = UNSET
    label_mappings: list[TriggerLabelMappingInput] | None | Unset = UNSET
    rate_per_minute: int | None | Unset = UNSET
    rotate_secret: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, TriggerKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        enabled: bool | None | Unset
        if isinstance(self.enabled, Unset):
            enabled = UNSET
        else:
            enabled = self.enabled

        target_kind: None | str | Unset
        if isinstance(self.target_kind, Unset):
            target_kind = UNSET
        elif isinstance(self.target_kind, TriggerTargetKindEnum):
            target_kind = self.target_kind.value
        else:
            target_kind = self.target_kind

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        standing_order_id: None | str | Unset
        if isinstance(self.standing_order_id, Unset):
            standing_order_id = UNSET
        else:
            standing_order_id = self.standing_order_id

        pipeline: None | str | Unset
        if isinstance(self.pipeline, Unset):
            pipeline = UNSET
        else:
            pipeline = self.pipeline

        work_employee: None | str | Unset
        if isinstance(self.work_employee, Unset):
            work_employee = UNSET
        else:
            work_employee = self.work_employee

        work_duty: None | str | Unset
        if isinstance(self.work_duty, Unset):
            work_duty = UNSET
        elif isinstance(self.work_duty, DutyEnum):
            work_duty = self.work_duty.value
        else:
            work_duty = self.work_duty

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        intake_action: None | str | Unset
        if isinstance(self.intake_action, Unset):
            intake_action = UNSET
        elif isinstance(self.intake_action, TriggerIntakeActionEnum):
            intake_action = self.intake_action.value
        else:
            intake_action = self.intake_action

        authority_kinds: list[str] | None | Unset
        if isinstance(self.authority_kinds, Unset):
            authority_kinds = UNSET
        elif isinstance(self.authority_kinds, list):
            authority_kinds = []
            for authority_kinds_type_0_item_data in self.authority_kinds:
                authority_kinds_type_0_item = authority_kinds_type_0_item_data.value
                authority_kinds.append(authority_kinds_type_0_item)

        else:
            authority_kinds = self.authority_kinds

        event_types: list[str] | None | Unset
        if isinstance(self.event_types, Unset):
            event_types = UNSET
        elif isinstance(self.event_types, list):
            event_types = self.event_types

        else:
            event_types = self.event_types

        filter_: None | str | Unset
        if isinstance(self.filter_, Unset):
            filter_ = UNSET
        else:
            filter_ = self.filter_

        chat_link_id: None | str | Unset
        if isinstance(self.chat_link_id, Unset):
            chat_link_id = UNSET
        else:
            chat_link_id = self.chat_link_id

        chat_sender: None | str | Unset
        if isinstance(self.chat_sender, Unset):
            chat_sender = UNSET
        else:
            chat_sender = self.chat_sender

        label_mappings: list[dict[str, Any]] | None | Unset
        if isinstance(self.label_mappings, Unset):
            label_mappings = UNSET
        elif isinstance(self.label_mappings, list):
            label_mappings = []
            for label_mappings_type_0_item_data in self.label_mappings:
                label_mappings_type_0_item = label_mappings_type_0_item_data.to_dict()
                label_mappings.append(label_mappings_type_0_item)

        else:
            label_mappings = self.label_mappings

        rate_per_minute: int | None | Unset
        if isinstance(self.rate_per_minute, Unset):
            rate_per_minute = UNSET
        else:
            rate_per_minute = self.rate_per_minute

        rotate_secret = self.rotate_secret

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if target_kind is not UNSET:
            field_dict["TargetKind"] = target_kind
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if standing_order_id is not UNSET:
            field_dict["StandingOrderId"] = standing_order_id
        if pipeline is not UNSET:
            field_dict["Pipeline"] = pipeline
        if work_employee is not UNSET:
            field_dict["WorkEmployee"] = work_employee
        if work_duty is not UNSET:
            field_dict["WorkDuty"] = work_duty
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if intake_action is not UNSET:
            field_dict["IntakeAction"] = intake_action
        if authority_kinds is not UNSET:
            field_dict["AuthorityKinds"] = authority_kinds
        if event_types is not UNSET:
            field_dict["EventTypes"] = event_types
        if filter_ is not UNSET:
            field_dict["Filter"] = filter_
        if chat_link_id is not UNSET:
            field_dict["ChatLinkId"] = chat_link_id
        if chat_sender is not UNSET:
            field_dict["ChatSender"] = chat_sender
        if label_mappings is not UNSET:
            field_dict["LabelMappings"] = label_mappings
        if rate_per_minute is not UNSET:
            field_dict["RatePerMinute"] = rate_per_minute
        if rotate_secret is not UNSET:
            field_dict["RotateSecret"] = rotate_secret

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.trigger_label_mapping_input import TriggerLabelMappingInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_kind(data: object) -> None | TriggerKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = TriggerKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TriggerKindEnum | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_enabled(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        enabled = _parse_enabled(d.pop("Enabled", UNSET))

        def _parse_target_kind(data: object) -> None | TriggerTargetKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                target_kind_type_0 = TriggerTargetKindEnum(data)

                return target_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TriggerTargetKindEnum | Unset, data)

        target_kind = _parse_target_kind(d.pop("TargetKind", UNSET))

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_standing_order_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        standing_order_id = _parse_standing_order_id(d.pop("StandingOrderId", UNSET))

        def _parse_pipeline(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline = _parse_pipeline(d.pop("Pipeline", UNSET))

        def _parse_work_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        work_employee = _parse_work_employee(d.pop("WorkEmployee", UNSET))

        def _parse_work_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                work_duty_type_0 = DutyEnum(data)

                return work_duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        work_duty = _parse_work_duty(d.pop("WorkDuty", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_intake_action(data: object) -> None | TriggerIntakeActionEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                intake_action_type_0 = TriggerIntakeActionEnum(data)

                return intake_action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TriggerIntakeActionEnum | Unset, data)

        intake_action = _parse_intake_action(d.pop("IntakeAction", UNSET))

        def _parse_authority_kinds(data: object) -> list[AuthorityKindEnum] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                authority_kinds_type_0 = []
                _authority_kinds_type_0 = data
                for authority_kinds_type_0_item_data in _authority_kinds_type_0:
                    authority_kinds_type_0_item = AuthorityKindEnum(authority_kinds_type_0_item_data)

                    authority_kinds_type_0.append(authority_kinds_type_0_item)

                return authority_kinds_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[AuthorityKindEnum] | None | Unset, data)

        authority_kinds = _parse_authority_kinds(d.pop("AuthorityKinds", UNSET))

        def _parse_event_types(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                event_types_type_0 = cast(list[str], data)

                return event_types_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        event_types = _parse_event_types(d.pop("EventTypes", UNSET))

        def _parse_filter_(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        filter_ = _parse_filter_(d.pop("Filter", UNSET))

        def _parse_chat_link_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        chat_link_id = _parse_chat_link_id(d.pop("ChatLinkId", UNSET))

        def _parse_chat_sender(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        chat_sender = _parse_chat_sender(d.pop("ChatSender", UNSET))

        def _parse_label_mappings(data: object) -> list[TriggerLabelMappingInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                label_mappings_type_0 = []
                _label_mappings_type_0 = data
                for label_mappings_type_0_item_data in _label_mappings_type_0:
                    label_mappings_type_0_item = TriggerLabelMappingInput.from_dict(label_mappings_type_0_item_data)

                    label_mappings_type_0.append(label_mappings_type_0_item)

                return label_mappings_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[TriggerLabelMappingInput] | None | Unset, data)

        label_mappings = _parse_label_mappings(d.pop("LabelMappings", UNSET))

        def _parse_rate_per_minute(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        rate_per_minute = _parse_rate_per_minute(d.pop("RatePerMinute", UNSET))

        rotate_secret = d.pop("RotateSecret", UNSET)

        trigger_write_request = cls(
            name=name,
            kind=kind,
            enabled=enabled,
            target_kind=target_kind,
            employee=employee,
            standing_order_id=standing_order_id,
            pipeline=pipeline,
            work_employee=work_employee,
            work_duty=work_duty,
            vessel_id=vessel_id,
            intake_action=intake_action,
            authority_kinds=authority_kinds,
            event_types=event_types,
            filter_=filter_,
            chat_link_id=chat_link_id,
            chat_sender=chat_sender,
            label_mappings=label_mappings,
            rate_per_minute=rate_per_minute,
            rotate_secret=rotate_secret,
        )

        trigger_write_request.additional_properties = d
        return trigger_write_request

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
