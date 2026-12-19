from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.executive_turn_settings_input import ExecutiveTurnSettingsInput
    from ..models.retune_routing import RetuneRouting
    from ..models.retune_trial_options import RetuneTrialOptions


T = TypeVar("T", bound="RetuneRequest")

_WIRE_NAMES = camel_names(
    "PromptTemplateName",
    "Instructions",
    "AdditionalInstructions",
    "Duties",
    "Routing",
    "TurnSettings",
    "SkillIds",
    "VesselId",
    "FleetId",
    "Reason",
    "Evidence",
    "ConfirmationMessageId",
    "Trial",
)


@_attrs_define
class RetuneRequest:
    """
    Attributes:
        prompt_template_name (None | str | Unset):
        instructions (None | str | Unset):
        additional_instructions (None | str | Unset):
        duties (list[DutyEnum] | None | Unset):
        routing (None | RetuneRouting | Unset):
        turn_settings (ExecutiveTurnSettingsInput | None | Unset):
        skill_ids (list[str] | None | Unset):
        vessel_id (None | str | Unset):
        fleet_id (None | str | Unset):
        reason (None | str | Unset):
        evidence (list[str] | None | Unset):
        confirmation_message_id (None | str | Unset):
        trial (None | RetuneTrialOptions | Unset):
    """

    prompt_template_name: None | str | Unset = UNSET
    instructions: None | str | Unset = UNSET
    additional_instructions: None | str | Unset = UNSET
    duties: list[DutyEnum] | None | Unset = UNSET
    routing: None | RetuneRouting | Unset = UNSET
    turn_settings: ExecutiveTurnSettingsInput | None | Unset = UNSET
    skill_ids: list[str] | None | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    evidence: list[str] | None | Unset = UNSET
    confirmation_message_id: None | str | Unset = UNSET
    trial: None | RetuneTrialOptions | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.executive_turn_settings_input import ExecutiveTurnSettingsInput  # noqa: PLC0415
        from ..models.retune_routing import RetuneRouting  # noqa: PLC0415
        from ..models.retune_trial_options import RetuneTrialOptions  # noqa: PLC0415

        prompt_template_name: None | str | Unset
        if isinstance(self.prompt_template_name, Unset):
            prompt_template_name = UNSET
        else:
            prompt_template_name = self.prompt_template_name

        instructions: None | str | Unset
        if isinstance(self.instructions, Unset):
            instructions = UNSET
        else:
            instructions = self.instructions

        additional_instructions: None | str | Unset
        if isinstance(self.additional_instructions, Unset):
            additional_instructions = UNSET
        else:
            additional_instructions = self.additional_instructions

        duties: list[str] | None | Unset
        if isinstance(self.duties, Unset):
            duties = UNSET
        elif isinstance(self.duties, list):
            duties = []
            for duties_type_0_item_data in self.duties:
                duties_type_0_item = duties_type_0_item_data.value
                duties.append(duties_type_0_item)

        else:
            duties = self.duties

        routing: dict[str, Any] | None | Unset
        if isinstance(self.routing, Unset):
            routing = UNSET
        elif isinstance(self.routing, RetuneRouting):
            routing = self.routing.to_dict()
        else:
            routing = self.routing

        turn_settings: dict[str, Any] | None | Unset
        if isinstance(self.turn_settings, Unset):
            turn_settings = UNSET
        elif isinstance(self.turn_settings, ExecutiveTurnSettingsInput):
            turn_settings = self.turn_settings.to_dict()
        else:
            turn_settings = self.turn_settings

        skill_ids: list[str] | None | Unset
        if isinstance(self.skill_ids, Unset):
            skill_ids = UNSET
        elif isinstance(self.skill_ids, list):
            skill_ids = self.skill_ids

        else:
            skill_ids = self.skill_ids

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        evidence: list[str] | None | Unset
        if isinstance(self.evidence, Unset):
            evidence = UNSET
        elif isinstance(self.evidence, list):
            evidence = self.evidence

        else:
            evidence = self.evidence

        confirmation_message_id: None | str | Unset
        if isinstance(self.confirmation_message_id, Unset):
            confirmation_message_id = UNSET
        else:
            confirmation_message_id = self.confirmation_message_id

        trial: dict[str, Any] | None | Unset
        if isinstance(self.trial, Unset):
            trial = UNSET
        elif isinstance(self.trial, RetuneTrialOptions):
            trial = self.trial.to_dict()
        else:
            trial = self.trial

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if prompt_template_name is not UNSET:
            field_dict["PromptTemplateName"] = prompt_template_name
        if instructions is not UNSET:
            field_dict["Instructions"] = instructions
        if additional_instructions is not UNSET:
            field_dict["AdditionalInstructions"] = additional_instructions
        if duties is not UNSET:
            field_dict["Duties"] = duties
        if routing is not UNSET:
            field_dict["Routing"] = routing
        if turn_settings is not UNSET:
            field_dict["TurnSettings"] = turn_settings
        if skill_ids is not UNSET:
            field_dict["SkillIds"] = skill_ids
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if evidence is not UNSET:
            field_dict["Evidence"] = evidence
        if confirmation_message_id is not UNSET:
            field_dict["ConfirmationMessageId"] = confirmation_message_id
        if trial is not UNSET:
            field_dict["Trial"] = trial

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.executive_turn_settings_input import ExecutiveTurnSettingsInput  # noqa: PLC0415
        from ..models.retune_routing import RetuneRouting  # noqa: PLC0415
        from ..models.retune_trial_options import RetuneTrialOptions  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_prompt_template_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt_template_name = _parse_prompt_template_name(d.pop("PromptTemplateName", UNSET))

        def _parse_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        instructions = _parse_instructions(d.pop("Instructions", UNSET))

        def _parse_additional_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        additional_instructions = _parse_additional_instructions(d.pop("AdditionalInstructions", UNSET))

        def _parse_duties(data: object) -> list[DutyEnum] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                duties_type_0 = []
                _duties_type_0 = data
                for duties_type_0_item_data in _duties_type_0:
                    duties_type_0_item = DutyEnum(duties_type_0_item_data)

                    duties_type_0.append(duties_type_0_item)

                return duties_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[DutyEnum] | None | Unset, data)

        duties = _parse_duties(d.pop("Duties", UNSET))

        def _parse_routing(data: object) -> None | RetuneRouting | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                routing_type_0 = RetuneRouting.from_dict(data)

                return routing_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RetuneRouting | Unset, data)

        routing = _parse_routing(d.pop("Routing", UNSET))

        def _parse_turn_settings(data: object) -> ExecutiveTurnSettingsInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                turn_settings_type_0 = ExecutiveTurnSettingsInput.from_dict(data)

                return turn_settings_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ExecutiveTurnSettingsInput | None | Unset, data)

        turn_settings = _parse_turn_settings(d.pop("TurnSettings", UNSET))

        def _parse_skill_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                skill_ids_type_0 = cast(list[str], data)

                return skill_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        skill_ids = _parse_skill_ids(d.pop("SkillIds", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_evidence(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                evidence_type_0 = cast(list[str], data)

                return evidence_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        evidence = _parse_evidence(d.pop("Evidence", UNSET))

        def _parse_confirmation_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        confirmation_message_id = _parse_confirmation_message_id(d.pop("ConfirmationMessageId", UNSET))

        def _parse_trial(data: object) -> None | RetuneTrialOptions | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                trial_type_0 = RetuneTrialOptions.from_dict(data)

                return trial_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RetuneTrialOptions | Unset, data)

        trial = _parse_trial(d.pop("Trial", UNSET))

        retune_request = cls(
            prompt_template_name=prompt_template_name,
            instructions=instructions,
            additional_instructions=additional_instructions,
            duties=duties,
            routing=routing,
            turn_settings=turn_settings,
            skill_ids=skill_ids,
            vessel_id=vessel_id,
            fleet_id=fleet_id,
            reason=reason,
            evidence=evidence,
            confirmation_message_id=confirmation_message_id,
            trial=trial,
        )

        retune_request.additional_properties = d
        return retune_request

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
